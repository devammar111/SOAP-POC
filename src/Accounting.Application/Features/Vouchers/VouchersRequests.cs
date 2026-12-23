using MediatR;

namespace Accounting.Application;

public sealed record CreateVoucher(VoucherInput Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Create";
    object IOperation.Input => Input;
}

public sealed record GetVoucherById(EntityKey Input) : IQuery<VoucherView>
{
    public string Permission => "Vouchers.Read";
    object IOperation.Input => Input;
}

public sealed record GetVouchers(VoucherFilter Input) : IQuery<PagedVoucherView>
{
    public string Permission => "Vouchers.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateVoucher(VoucherChange Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Update";
    object IOperation.Input => Input;
}

public sealed record DeleteVoucher(VersionKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "Vouchers.Delete";
    object IOperation.Input => Input;
}

public sealed record SubmitVoucherForApproval(VersionKey Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Update";
    object IOperation.Input => Input;
}

public sealed record ApproveVoucher(VersionKey Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Approve";
    object IOperation.Input => Input;
}

public sealed record RejectVoucher(VersionKey Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Approve";
    object IOperation.Input => Input;
}

public sealed record PostVoucher(DocumentAction Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Post";
    object IOperation.Input => Input;
}

public sealed record ReverseVoucher(DocumentReversal Input) : ICommand<VoucherView>
{
    public string Permission => "Vouchers.Reverse";
    object IOperation.Input => Input;
}

internal sealed class VouchersHandlers(VouchersOperations operations) :
    IRequestHandler<CreateVoucher, VoucherView>,
    IRequestHandler<GetVoucherById, VoucherView>,
    IRequestHandler<GetVouchers, PagedVoucherView>,
    IRequestHandler<UpdateVoucher, VoucherView>,
    IRequestHandler<DeleteVoucher, Acknowledgement>,
    IRequestHandler<SubmitVoucherForApproval, VoucherView>,
    IRequestHandler<ApproveVoucher, VoucherView>,
    IRequestHandler<RejectVoucher, VoucherView>,
    IRequestHandler<PostVoucher, VoucherView>,
    IRequestHandler<ReverseVoucher, VoucherView>
{
    public Task<VoucherView> Handle(CreateVoucher request, CancellationToken cancellationToken) =>
        operations.CreateVoucher(request.Input, cancellationToken);

    public Task<VoucherView> Handle(GetVoucherById request, CancellationToken cancellationToken) =>
        operations.GetVoucherById(request.Input, cancellationToken);

    public Task<PagedVoucherView> Handle(GetVouchers request, CancellationToken cancellationToken) =>
        operations.GetVouchers(request.Input, cancellationToken);

    public Task<VoucherView> Handle(UpdateVoucher request, CancellationToken cancellationToken) =>
        operations.UpdateVoucher(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteVoucher request, CancellationToken cancellationToken) =>
        operations.DeleteVoucher(request.Input, cancellationToken);

    public Task<VoucherView> Handle(SubmitVoucherForApproval request, CancellationToken cancellationToken) =>
        operations.SubmitVoucherForApproval(request.Input, cancellationToken);

    public Task<VoucherView> Handle(ApproveVoucher request, CancellationToken cancellationToken) =>
        operations.ApproveVoucher(request.Input, cancellationToken);

    public Task<VoucherView> Handle(RejectVoucher request, CancellationToken cancellationToken) =>
        operations.RejectVoucher(request.Input, cancellationToken);

    public Task<VoucherView> Handle(PostVoucher request, CancellationToken cancellationToken) =>
        operations.PostVoucher(request.Input, cancellationToken);

    public Task<VoucherView> Handle(ReverseVoucher request, CancellationToken cancellationToken) =>
        operations.ReverseVoucher(request.Input, cancellationToken);
}
