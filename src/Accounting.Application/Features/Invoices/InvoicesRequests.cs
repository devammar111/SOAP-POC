using MediatR;

namespace Accounting.Application;

public sealed record CreateInvoice(InvoiceInput Input) : ICommand<InvoiceView>
{
    public string Permission => "Invoices.Create";
    object IOperation.Input => Input;
}

public sealed record GetInvoiceById(EntityKey Input) : IQuery<InvoiceView>
{
    public string Permission => "Invoices.Read";
    object IOperation.Input => Input;
}

public sealed record GetInvoices(InvoiceFilter Input) : IQuery<PagedInvoiceView>
{
    public string Permission => "Invoices.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateInvoice(InvoiceChange Input) : ICommand<InvoiceView>
{
    public string Permission => "Invoices.Update";
    object IOperation.Input => Input;
}

public sealed record DeleteInvoice(VersionKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Invoices.Delete";
    object IOperation.Input => Input;
}

public sealed record ApproveInvoice(VersionKey Input) : ICommand<InvoiceView>
{
    public string Permission => "Invoices.Approve";
    object IOperation.Input => Input;
}

public sealed record IssueInvoice(DocumentAction Input) : ICommand<InvoiceView>
{
    public string Permission => "Invoices.Issue";
    object IOperation.Input => Input;
}

public sealed record CancelInvoice(DocumentReversal Input) : ICommand<InvoiceView>
{
    public string Permission => "Invoices.Cancel";
    object IOperation.Input => Input;
}

public sealed record GetOutstandingInvoices(InvoiceFilter Input) : IQuery<PagedInvoiceView>
{
    public string Permission => "Invoices.Read";
    object IOperation.Input => Input;
}

public sealed record GetInvoicesByCustomer(InvoiceFilter Input) : IQuery<PagedInvoiceView>
{
    public string Permission => "Invoices.Read";
    object IOperation.Input => Input;
}

public sealed record GetInvoicesBySupplier(InvoiceFilter Input) : IQuery<PagedInvoiceView>
{
    public string Permission => "Invoices.Read";
    object IOperation.Input => Input;
}

internal sealed class InvoicesHandlers(InvoicesOperations operations) :
    IRequestHandler<CreateInvoice, InvoiceView>,
    IRequestHandler<GetInvoiceById, InvoiceView>,
    IRequestHandler<GetInvoices, PagedInvoiceView>,
    IRequestHandler<UpdateInvoice, InvoiceView>,
    IRequestHandler<DeleteInvoice, Acknowledgement>,
    IRequestHandler<ApproveInvoice, InvoiceView>,
    IRequestHandler<IssueInvoice, InvoiceView>,
    IRequestHandler<CancelInvoice, InvoiceView>,
    IRequestHandler<GetOutstandingInvoices, PagedInvoiceView>,
    IRequestHandler<GetInvoicesByCustomer, PagedInvoiceView>,
    IRequestHandler<GetInvoicesBySupplier, PagedInvoiceView>
{
    public Task<InvoiceView> Handle(CreateInvoice request, CancellationToken cancellationToken) =>
        operations.CreateInvoice(request.Input, cancellationToken);

    public Task<InvoiceView> Handle(GetInvoiceById request, CancellationToken cancellationToken) =>
        operations.GetInvoiceById(request.Input, cancellationToken);

    public Task<PagedInvoiceView> Handle(GetInvoices request, CancellationToken cancellationToken) =>
        operations.GetInvoices(request.Input, cancellationToken);

    public Task<InvoiceView> Handle(UpdateInvoice request, CancellationToken cancellationToken) =>
        operations.UpdateInvoice(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteInvoice request, CancellationToken cancellationToken) =>
        operations.DeleteInvoice(request.Input, cancellationToken);

    public Task<InvoiceView> Handle(ApproveInvoice request, CancellationToken cancellationToken) =>
        operations.ApproveInvoice(request.Input, cancellationToken);

    public Task<InvoiceView> Handle(IssueInvoice request, CancellationToken cancellationToken) =>
        operations.IssueInvoice(request.Input, cancellationToken);

    public Task<InvoiceView> Handle(CancelInvoice request, CancellationToken cancellationToken) =>
        operations.CancelInvoice(request.Input, cancellationToken);

    public Task<PagedInvoiceView> Handle(GetOutstandingInvoices request, CancellationToken cancellationToken) =>
        operations.GetOutstandingInvoices(request.Input, cancellationToken);

    public Task<PagedInvoiceView> Handle(GetInvoicesByCustomer request, CancellationToken cancellationToken) =>
        operations.GetInvoicesByCustomer(request.Input, cancellationToken);

    public Task<PagedInvoiceView> Handle(GetInvoicesBySupplier request, CancellationToken cancellationToken) =>
        operations.GetInvoicesBySupplier(request.Input, cancellationToken);
}
