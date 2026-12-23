using MediatR;

namespace Accounting.Application;

public sealed record Login(LoginInput Input) : ICommand<TokenView>
{
    public string Permission => "Anonymous";
    object IOperation.Input => Input;
}

public sealed record RefreshToken(RefreshInput Input) : ICommand<TokenView>
{
    public string Permission => "Anonymous";
    object IOperation.Input => Input;
}

public sealed record RevokeToken(RefreshInput Input) : ICommand<Acknowledgement>
{
    public string Permission => "Authenticated";
    object IOperation.Input => Input;
}

public sealed record ChangePassword(ChangePasswordInput Input) : ICommand<Acknowledgement>
{
    public string Permission => "Authenticated";
    object IOperation.Input => Input;
}

public sealed record GetCurrentUser(EmptyInput Input) : IQuery<UserView>
{
    public string Permission => "Authenticated";
    object IOperation.Input => Input;
}

public sealed record CreateUser(UserInput Input) : ICommand<UserView>
{
    public string Permission => "Users.Manage";
    object IOperation.Input => Input;
}

public sealed record GetUserById(EntityKey Input) : IQuery<UserView>
{
    public string Permission => "Users.Read";
    object IOperation.Input => Input;
}

public sealed record GetUsers(PageInput Input) : IQuery<PagedUserView>
{
    public string Permission => "Users.Read";
    object IOperation.Input => Input;
}

public sealed record SetUserRoles(UserRolesInput Input) : ICommand<UserView>
{
    public string Permission => "Users.Manage";
    object IOperation.Input => Input;
}

public sealed record RemoveUser(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Users.Manage";
    object IOperation.Input => Input;
}

internal sealed class IdentityHandlers(IIdentityOperations operations) :
    IRequestHandler<Login, TokenView>,
    IRequestHandler<RefreshToken, TokenView>,
    IRequestHandler<RevokeToken, Acknowledgement>,
    IRequestHandler<ChangePassword, Acknowledgement>,
    IRequestHandler<GetCurrentUser, UserView>,
    IRequestHandler<CreateUser, UserView>,
    IRequestHandler<GetUserById, UserView>,
    IRequestHandler<GetUsers, PagedUserView>,
    IRequestHandler<SetUserRoles, UserView>,
    IRequestHandler<RemoveUser, Acknowledgement>
{
    public Task<TokenView> Handle(Login request, CancellationToken cancellationToken) =>
        operations.Login(request.Input, cancellationToken);

    public Task<TokenView> Handle(RefreshToken request, CancellationToken cancellationToken) =>
        operations.RefreshToken(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(RevokeToken request, CancellationToken cancellationToken) =>
        operations.RevokeToken(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(ChangePassword request, CancellationToken cancellationToken) =>
        operations.ChangePassword(request.Input, cancellationToken);

    public Task<UserView> Handle(GetCurrentUser request, CancellationToken cancellationToken) =>
        operations.GetCurrentUser(request.Input, cancellationToken);

    public Task<UserView> Handle(CreateUser request, CancellationToken cancellationToken) =>
        operations.CreateUser(request.Input, cancellationToken);

    public Task<UserView> Handle(GetUserById request, CancellationToken cancellationToken) =>
        operations.GetUserById(request.Input, cancellationToken);

    public Task<PagedUserView> Handle(GetUsers request, CancellationToken cancellationToken) =>
        operations.GetUsers(request.Input, cancellationToken);

    public Task<UserView> Handle(SetUserRoles request, CancellationToken cancellationToken) =>
        operations.SetUserRoles(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(RemoveUser request, CancellationToken cancellationToken) =>
        operations.RemoveUser(request.Input, cancellationToken);
}

public interface IIdentityOperations
{
    Task<TokenView> Login(LoginInput input, CancellationToken cancellationToken);
    Task<TokenView> RefreshToken(RefreshInput input, CancellationToken cancellationToken);
    Task<Acknowledgement> RevokeToken(RefreshInput input, CancellationToken cancellationToken);
    Task<Acknowledgement> ChangePassword(ChangePasswordInput input, CancellationToken cancellationToken);
    Task<UserView> GetCurrentUser(EmptyInput input, CancellationToken cancellationToken);
    Task<UserView> CreateUser(UserInput input, CancellationToken cancellationToken);
    Task<UserView> GetUserById(EntityKey input, CancellationToken cancellationToken);
    Task<PagedUserView> GetUsers(PageInput input, CancellationToken cancellationToken);
    Task<UserView> SetUserRoles(UserRolesInput input, CancellationToken cancellationToken);
    Task<Acknowledgement> RemoveUser(EntityKey input, CancellationToken cancellationToken);
}
