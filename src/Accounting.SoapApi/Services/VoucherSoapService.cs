using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IVoucherSoapService", Namespace = "urn:accounting:vouchers:v1")]
public interface IVoucherSoapService
{
    [OperationContract(Action = "urn:accounting:vouchers:v1/CreateVoucher", ReplyAction = "urn:accounting:vouchers:v1/CreateVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> CreateVoucher(VoucherInput request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/GetVoucherById", ReplyAction = "urn:accounting:vouchers:v1/GetVoucherByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> GetVoucherById(EntityKey request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/GetVouchers", ReplyAction = "urn:accounting:vouchers:v1/GetVouchersResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedVoucherView> GetVouchers(VoucherFilter request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/UpdateVoucher", ReplyAction = "urn:accounting:vouchers:v1/UpdateVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> UpdateVoucher(VoucherChange request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/DeleteVoucher", ReplyAction = "urn:accounting:vouchers:v1/DeleteVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteVoucher(VersionKey request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/SubmitVoucherForApproval", ReplyAction = "urn:accounting:vouchers:v1/SubmitVoucherForApprovalResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> SubmitVoucherForApproval(VersionKey request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/ApproveVoucher", ReplyAction = "urn:accounting:vouchers:v1/ApproveVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> ApproveVoucher(VersionKey request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/RejectVoucher", ReplyAction = "urn:accounting:vouchers:v1/RejectVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> RejectVoucher(VersionKey request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/PostVoucher", ReplyAction = "urn:accounting:vouchers:v1/PostVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> PostVoucher(DocumentAction request);

    [OperationContract(Action = "urn:accounting:vouchers:v1/ReverseVoucher", ReplyAction = "urn:accounting:vouchers:v1/ReverseVoucherResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<VoucherView> ReverseVoucher(DocumentReversal request);
}

public sealed class VoucherSoapService(SoapDispatcher dispatcher) : IVoucherSoapService
{
    public Task<VoucherView> CreateVoucher(VoucherInput request) =>
        dispatcher.Send(() => new App.CreateVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> GetVoucherById(EntityKey request) =>
        dispatcher.Send(() => new App.GetVoucherById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedVoucherView> GetVouchers(VoucherFilter request) =>
        dispatcher.Send(() => new App.GetVouchers(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> UpdateVoucher(VoucherChange request) =>
        dispatcher.Send(() => new App.UpdateVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteVoucher(VersionKey request) =>
        dispatcher.Send(() => new App.DeleteVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> SubmitVoucherForApproval(VersionKey request) =>
        dispatcher.Send(() => new App.SubmitVoucherForApproval(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> ApproveVoucher(VersionKey request) =>
        dispatcher.Send(() => new App.ApproveVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> RejectVoucher(VersionKey request) =>
        dispatcher.Send(() => new App.RejectVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> PostVoucher(DocumentAction request) =>
        dispatcher.Send(() => new App.PostVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<VoucherView> ReverseVoucher(DocumentReversal request) =>
        dispatcher.Send(() => new App.ReverseVoucher(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
