using System.Security.Cryptography;
using System.Text.Json;
using Accounting.Domain;

namespace Accounting.Application;

internal sealed class AccountingWork(IAccountingStore store, CallerSession session, TimeProvider clock)
{
    public IAccountingStore Store => store;
    public Guid User => session.Identity!.UserId;
    public Guid Org => session.Identity!.OrganizationId;
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public static Acknowledgement Done => new(true);

    public async Task<T> Find<T>(IQueryable<T> query, CancellationToken ct) =>
        await store.First(query, ct) ?? throw new AccountingException("RESOURCE_NOT_FOUND", "The requested record was not found.");

    public async Task<(T[] Items, int Page, int Size, int Count)> Page<T>(
        IQueryable<T> query, int page, int size, CancellationToken ct)
    {
        (page, size) = PageBounds(page, size);
        var count = await store.Count(query, ct);
        var rows = await store.List(query.Skip((page - 1) * size).Take(size), ct);
        return (rows, page, size, count);
    }

    public static (int Page, int Size) PageBounds(int page, int size)
    {
        page = page == 0 ? 1 : page;
        size = size == 0 ? 50 : size;
        Rules.Require(page is >= 1 and <= 100_000 && size is >= 1 and <= 200,
            "VALIDATION_ERROR", "Page must be between 1 and 100000 and page size between 1 and 200.");
        return (page, size);
    }

    public static void DateBounds(DateOnly? from, DateOnly? to) =>
        Rules.Require(from != DateOnly.MinValue && to != DateOnly.MinValue && (from is null || to is null || from <= to),
            "VALIDATION_ERROR", "The report date range is invalid.");

    public async Task<string> Currency(string requested, CancellationToken ct)
    {
        var value = Rules.Text(requested, 3).ToUpperInvariant();
        var settings = await store.First(store.Read<AccountingSettings>(), ct);
        var currency = settings?.BaseCurrency ?? "PKR";
        Rules.Require(value.Length == 0 || value == currency, "VALIDATION_ERROR", "Cross-currency transactions are unsupported.");
        return currency;
    }

    public async Task<string> Number(string type, CancellationToken ct) =>
        FormattableString.Invariant($"{type}-{await store.NextNumber(Org, type, ct):D8}");

    public void Audit(string entity, Guid id, string operation, object? previous, object? next) =>
        store.Add(new AuditLog(Org, User, entity, id, operation, JsonSerializer.Serialize(previous),
            JsonSerializer.Serialize(next), Now, session.CorrelationId));

    public async Task<(Guid? Id, IdempotencyRecord Record)> Idempotency(string operation, string key, object input, CancellationToken ct)
    {
        key = Rules.Text(key, 100, true);
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input)));
        var existing = await store.First(store.Read<IdempotencyRecord>()
            .Where(row => row.Operation == operation && row.Key == key), ct);
        if (existing is null) return (null, new IdempotencyRecord(Org, operation, key, fingerprint, Now));
        Rules.Require(existing.Fingerprint == fingerprint, "DUPLICATE_TRANSACTION", "The idempotency key was used for a different request.");
        return (existing.ResultId, existing);
    }

    public void Complete(IdempotencyRecord record, Guid resultId)
    {
        record.Complete(resultId);
        store.Add(record);
    }
}
