using MediatR;

namespace Accounting.Application;

public sealed record CreateAccount(AccountInput Input) : ICommand<AccountView>
{
    public string Permission => "Accounts.Create";
    object IOperation.Input => Input;
}

public sealed record GetAccountById(EntityKey Input) : IQuery<AccountView>
{
    public string Permission => "Accounts.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccounts(AccountFilter Input) : IQuery<PagedAccountView>
{
    public string Permission => "Accounts.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateAccount(AccountChange Input) : ICommand<AccountView>
{
    public string Permission => "Accounts.Update";
    object IOperation.Input => Input;
}

public sealed record DeleteAccount(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Accounts.Delete";
    object IOperation.Input => Input;
}

internal sealed class AccountsHandlers(AccountsOperations operations) :
    IRequestHandler<CreateAccount, AccountView>,
    IRequestHandler<GetAccountById, AccountView>,
    IRequestHandler<GetAccounts, PagedAccountView>,
    IRequestHandler<UpdateAccount, AccountView>,
    IRequestHandler<DeleteAccount, Acknowledgement>
{
    public Task<AccountView> Handle(CreateAccount request, CancellationToken cancellationToken) =>
        operations.CreateAccount(request.Input, cancellationToken);

    public Task<AccountView> Handle(GetAccountById request, CancellationToken cancellationToken) =>
        operations.GetAccountById(request.Input, cancellationToken);

    public Task<PagedAccountView> Handle(GetAccounts request, CancellationToken cancellationToken) =>
        operations.GetAccounts(request.Input, cancellationToken);

    public Task<AccountView> Handle(UpdateAccount request, CancellationToken cancellationToken) =>
        operations.UpdateAccount(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteAccount request, CancellationToken cancellationToken) =>
        operations.DeleteAccount(request.Input, cancellationToken);
}
