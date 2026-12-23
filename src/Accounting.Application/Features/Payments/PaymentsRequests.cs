using MediatR;

namespace Accounting.Application;

public sealed record RecordPayment(PaymentInput Input) : ICommand<PaymentView>
{
    public string Permission => "Payments.Create";
    object IOperation.Input => Input;
}

public sealed record GetPaymentById(EntityKey Input) : IQuery<PaymentView>
{
    public string Permission => "Payments.Read";
    object IOperation.Input => Input;
}

public sealed record GetPayments(PaymentFilter Input) : IQuery<PagedPaymentView>
{
    public string Permission => "Payments.Read";
    object IOperation.Input => Input;
}

public sealed record GetPaymentsByInvoice(PaymentFilter Input) : IQuery<PagedPaymentView>
{
    public string Permission => "Payments.Read";
    object IOperation.Input => Input;
}

public sealed record ReversePayment(PaymentReversal Input) : ICommand<PaymentView>
{
    public string Permission => "Payments.Reverse";
    object IOperation.Input => Input;
}

internal sealed class PaymentsHandlers(PaymentsOperations operations) :
    IRequestHandler<RecordPayment, PaymentView>,
    IRequestHandler<GetPaymentById, PaymentView>,
    IRequestHandler<GetPayments, PagedPaymentView>,
    IRequestHandler<GetPaymentsByInvoice, PagedPaymentView>,
    IRequestHandler<ReversePayment, PaymentView>
{
    public Task<PaymentView> Handle(RecordPayment request, CancellationToken cancellationToken) =>
        operations.RecordPayment(request.Input, cancellationToken);

    public Task<PaymentView> Handle(GetPaymentById request, CancellationToken cancellationToken) =>
        operations.GetPaymentById(request.Input, cancellationToken);

    public Task<PagedPaymentView> Handle(GetPayments request, CancellationToken cancellationToken) =>
        operations.GetPayments(request.Input, cancellationToken);

    public Task<PagedPaymentView> Handle(GetPaymentsByInvoice request, CancellationToken cancellationToken) =>
        operations.GetPaymentsByInvoice(request.Input, cancellationToken);

    public Task<PaymentView> Handle(ReversePayment request, CancellationToken cancellationToken) =>
        operations.ReversePayment(request.Input, cancellationToken);
}
