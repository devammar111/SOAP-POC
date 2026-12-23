using System.Data;
using Accounting.Application;
using Accounting.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Accounting.Infrastructure.Persistence;

internal sealed class AccountingStore(AccountingDbContext db) : IAccountingStore
{
    public IQueryable<T> Read<T>() where T : class => db.Set<T>().AsNoTracking();
    public IQueryable<T> Write<T>() where T : class => db.Set<T>();
    public IQueryable<Voucher> Vouchers(bool tracked) =>
        (tracked ? Write<Voucher>() : Read<Voucher>()).Include(row => row.Entries);
    public IQueryable<Invoice> Invoices(bool tracked) =>
        (tracked ? Write<Invoice>() : Read<Invoice>()).Include(row => row.Items);
    public Task<T?> First<T>(IQueryable<T> query, CancellationToken ct) => query.FirstOrDefaultAsync(ct);
    public Task<T[]> List<T>(IQueryable<T> query, CancellationToken ct) => query.ToArrayAsync(ct);
    public Task<int> Count<T>(IQueryable<T> query, CancellationToken ct) => query.CountAsync(ct);
    public Task<bool> Any<T>(IQueryable<T> query, CancellationToken ct) => query.AnyAsync(ct);
    public void Add<T>(T entity) where T : class => db.Add(entity);
    public void Remove<T>(T entity) where T : class => db.Remove(entity);

    public async Task<long> NextNumber(Guid organizationId, string documentType, CancellationToken ct)
    {
        FormattableString sql = $"""
            INSERT INTO accounting."DocumentSequences" ("OrganizationId", "DocumentType", "LastNumber")
            VALUES ({organizationId}, {documentType}, 1)
            ON CONFLICT ("OrganizationId", "DocumentType") DO UPDATE
            SET "LastNumber" = accounting."DocumentSequences"."LastNumber" + 1
            RETURNING "LastNumber" AS "Value"
            """;
        var rows = await db.Database.SqlQuery<long>(sql).ToListAsync(ct);
        return rows.Single();
    }

    public async Task<T> Snapshot<T>(Func<Task<T>> action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        await db.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY", ct);
        var result = await action();
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<T> Transact<T>(Guid? tenant, Func<Task<T>> action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            if (tenant is { } id)
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString("D")}, 0))", ct);
            var result = await action();
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccountingException("CONCURRENCY_CONFLICT", "The record changed during the operation.");
        }
        catch (Exception exception) when (exception is PostgresException || exception.InnerException is PostgresException)
        {
            var postgres = (exception as PostgresException ?? exception.InnerException as PostgresException)!;
            throw postgres.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => new AccountingException(
                    postgres.ConstraintName is { } constraint && (constraint.Contains("Payment") || constraint.Contains("Reversal")
                        || constraint.Contains("Ledger") || constraint.Contains("Idempotency"))
                        ? "DUPLICATE_TRANSACTION" : "DUPLICATE_RESOURCE", "A conflicting record already exists."),
                PostgresErrorCodes.CheckViolation or PostgresErrorCodes.ForeignKeyViolation =>
                    new AccountingException("VALIDATION_ERROR", "The record violates an accounting constraint."),
                PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected =>
                    new AccountingException("CONCURRENCY_CONFLICT", "A concurrent operation conflicted. Retry with current data."),
                _ => exception
            };
        }
    }
}
