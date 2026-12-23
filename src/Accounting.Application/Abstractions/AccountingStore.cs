using Accounting.Domain;

namespace Accounting.Application;

public interface IAccountingStore
{
    IQueryable<T> Read<T>() where T : class;
    IQueryable<T> Write<T>() where T : class;
    IQueryable<Voucher> Vouchers(bool tracked);
    IQueryable<Invoice> Invoices(bool tracked);
    Task<T?> First<T>(IQueryable<T> query, CancellationToken ct);
    Task<T[]> List<T>(IQueryable<T> query, CancellationToken ct);
    Task<int> Count<T>(IQueryable<T> query, CancellationToken ct);
    Task<bool> Any<T>(IQueryable<T> query, CancellationToken ct);
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task<long> NextNumber(Guid organizationId, string documentType, CancellationToken ct);
    Task<T> Transact<T>(Guid? tenant, Func<Task<T>> action, CancellationToken ct);
    Task<T> Snapshot<T>(Func<Task<T>> action, CancellationToken ct);
}

public interface IOrganizationDirectory
{
    Task AssignOwner(Guid organizationId, Guid userId, CancellationToken ct);
}

public sealed record OperationIdentity(Guid UserId, Guid OrganizationId, string UserName,
    string[] Roles, string[] Permissions);

public sealed class CallerSession
{
    public OperationIdentity? Identity { get; private set; }
    public string CorrelationId { get; private set; } = Guid.NewGuid().ToString("N");

    public void Bind(OperationIdentity? identity, string correlationId)
    {
        Identity = identity;
        CorrelationId = correlationId;
    }
}

public interface IOperationAuthorization
{
    Task<bool> Allows(string permission, CancellationToken ct);
}

public interface IOperation
{
    string Permission { get; }
    object Input { get; }
}

public interface IQuery<out T> : IOperation, MediatR.IRequest<T>;
public interface ICommand<out T> : IOperation, MediatR.IRequest<T>;
