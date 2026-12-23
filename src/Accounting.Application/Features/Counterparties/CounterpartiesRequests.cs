using MediatR;

namespace Accounting.Application;

public sealed record CreateCustomer(PartyInput Input) : ICommand<PartyView>
{
    public string Permission => "Customers.Manage";
    object IOperation.Input => Input;
}

public sealed record GetCustomerById(EntityKey Input) : IQuery<PartyView>
{
    public string Permission => "Customers.Read";
    object IOperation.Input => Input;
}

public sealed record GetCustomers(PageInput Input) : IQuery<PagedPartyView>
{
    public string Permission => "Customers.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateCustomer(PartyChange Input) : ICommand<PartyView>
{
    public string Permission => "Customers.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteCustomer(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Customers.Manage";
    object IOperation.Input => Input;
}

public sealed record CreateSupplier(PartyInput Input) : ICommand<PartyView>
{
    public string Permission => "Suppliers.Manage";
    object IOperation.Input => Input;
}

public sealed record GetSupplierById(EntityKey Input) : IQuery<PartyView>
{
    public string Permission => "Suppliers.Read";
    object IOperation.Input => Input;
}

public sealed record GetSuppliers(PageInput Input) : IQuery<PagedPartyView>
{
    public string Permission => "Suppliers.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateSupplier(PartyChange Input) : ICommand<PartyView>
{
    public string Permission => "Suppliers.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteSupplier(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Suppliers.Manage";
    object IOperation.Input => Input;
}

internal sealed class CounterpartiesHandlers(CounterpartiesOperations operations) :
    IRequestHandler<CreateCustomer, PartyView>,
    IRequestHandler<GetCustomerById, PartyView>,
    IRequestHandler<GetCustomers, PagedPartyView>,
    IRequestHandler<UpdateCustomer, PartyView>,
    IRequestHandler<DeleteCustomer, Acknowledgement>,
    IRequestHandler<CreateSupplier, PartyView>,
    IRequestHandler<GetSupplierById, PartyView>,
    IRequestHandler<GetSuppliers, PagedPartyView>,
    IRequestHandler<UpdateSupplier, PartyView>,
    IRequestHandler<DeleteSupplier, Acknowledgement>
{
    public Task<PartyView> Handle(CreateCustomer request, CancellationToken cancellationToken) =>
        operations.CreateCustomer(request.Input, cancellationToken);

    public Task<PartyView> Handle(GetCustomerById request, CancellationToken cancellationToken) =>
        operations.GetCustomerById(request.Input, cancellationToken);

    public Task<PagedPartyView> Handle(GetCustomers request, CancellationToken cancellationToken) =>
        operations.GetCustomers(request.Input, cancellationToken);

    public Task<PartyView> Handle(UpdateCustomer request, CancellationToken cancellationToken) =>
        operations.UpdateCustomer(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteCustomer request, CancellationToken cancellationToken) =>
        operations.DeleteCustomer(request.Input, cancellationToken);

    public Task<PartyView> Handle(CreateSupplier request, CancellationToken cancellationToken) =>
        operations.CreateSupplier(request.Input, cancellationToken);

    public Task<PartyView> Handle(GetSupplierById request, CancellationToken cancellationToken) =>
        operations.GetSupplierById(request.Input, cancellationToken);

    public Task<PagedPartyView> Handle(GetSuppliers request, CancellationToken cancellationToken) =>
        operations.GetSuppliers(request.Input, cancellationToken);

    public Task<PartyView> Handle(UpdateSupplier request, CancellationToken cancellationToken) =>
        operations.UpdateSupplier(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteSupplier request, CancellationToken cancellationToken) =>
        operations.DeleteSupplier(request.Input, cancellationToken);
}
