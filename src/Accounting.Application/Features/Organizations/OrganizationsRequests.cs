using MediatR;

namespace Accounting.Application;

public sealed record CreateOrganization(OrganizationInput Input) : ICommand<OrganizationView>
{
    public string Permission => "Organizations.Create";
    object IOperation.Input => Input;
}

public sealed record GetOrganizationById(EntityKey Input) : IQuery<OrganizationView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record GetOrganizations(PageInput Input) : IQuery<PagedOrganizationView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record UpdateOrganization(OrganizationChange Input) : ICommand<OrganizationView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteOrganization(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record CreateAccountingSettings(SettingsInput Input) : ICommand<SettingsView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record GetAccountingSettings(EmptyInput Input) : IQuery<SettingsView>
{
    public string Permission => "Settings.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateAccountingSettings(SettingsInput Input) : ICommand<SettingsView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteAccountingSettings(EmptyInput Input) : ICommand<Acknowledgement>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record CreateAccountMapping(MappingInput Input) : ICommand<MappingView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record GetAccountMapping(MappingKey Input) : IQuery<MappingView>
{
    public string Permission => "Settings.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccountMappings(EmptyInput Input) : IQuery<MappingView[]>
{
    public string Permission => "Settings.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateAccountMapping(MappingInput Input) : ICommand<MappingView>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteAccountMapping(MappingKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Organizations.Manage";
    object IOperation.Input => Input;
}

internal sealed class OrganizationsHandlers(OrganizationsOperations operations) :
    IRequestHandler<CreateOrganization, OrganizationView>,
    IRequestHandler<GetOrganizationById, OrganizationView>,
    IRequestHandler<GetOrganizations, PagedOrganizationView>,
    IRequestHandler<UpdateOrganization, OrganizationView>,
    IRequestHandler<DeleteOrganization, Acknowledgement>,
    IRequestHandler<CreateAccountingSettings, SettingsView>,
    IRequestHandler<GetAccountingSettings, SettingsView>,
    IRequestHandler<UpdateAccountingSettings, SettingsView>,
    IRequestHandler<DeleteAccountingSettings, Acknowledgement>,
    IRequestHandler<CreateAccountMapping, MappingView>,
    IRequestHandler<GetAccountMapping, MappingView>,
    IRequestHandler<GetAccountMappings, MappingView[]>,
    IRequestHandler<UpdateAccountMapping, MappingView>,
    IRequestHandler<DeleteAccountMapping, Acknowledgement>
{
    public Task<OrganizationView> Handle(CreateOrganization request, CancellationToken cancellationToken) =>
        operations.CreateOrganization(request.Input, cancellationToken);

    public Task<OrganizationView> Handle(GetOrganizationById request, CancellationToken cancellationToken) =>
        operations.GetOrganizationById(request.Input, cancellationToken);

    public Task<PagedOrganizationView> Handle(GetOrganizations request, CancellationToken cancellationToken) =>
        operations.GetOrganizations(request.Input, cancellationToken);

    public Task<OrganizationView> Handle(UpdateOrganization request, CancellationToken cancellationToken) =>
        operations.UpdateOrganization(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteOrganization request, CancellationToken cancellationToken) =>
        operations.DeleteOrganization(request.Input, cancellationToken);

    public Task<SettingsView> Handle(CreateAccountingSettings request, CancellationToken cancellationToken) =>
        operations.CreateAccountingSettings(request.Input, cancellationToken);

    public Task<SettingsView> Handle(GetAccountingSettings request, CancellationToken cancellationToken) =>
        operations.GetAccountingSettings(request.Input, cancellationToken);

    public Task<SettingsView> Handle(UpdateAccountingSettings request, CancellationToken cancellationToken) =>
        operations.UpdateAccountingSettings(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteAccountingSettings request, CancellationToken cancellationToken) =>
        operations.DeleteAccountingSettings(request.Input, cancellationToken);

    public Task<MappingView> Handle(CreateAccountMapping request, CancellationToken cancellationToken) =>
        operations.CreateAccountMapping(request.Input, cancellationToken);

    public Task<MappingView> Handle(GetAccountMapping request, CancellationToken cancellationToken) =>
        operations.GetAccountMapping(request.Input, cancellationToken);

    public Task<MappingView[]> Handle(GetAccountMappings request, CancellationToken cancellationToken) =>
        operations.GetAccountMappings(request.Input, cancellationToken);

    public Task<MappingView> Handle(UpdateAccountMapping request, CancellationToken cancellationToken) =>
        operations.UpdateAccountMapping(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteAccountMapping request, CancellationToken cancellationToken) =>
        operations.DeleteAccountMapping(request.Input, cancellationToken);
}
