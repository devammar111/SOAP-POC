using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IInvoiceSoapService", Namespace = "urn:accounting:invoices:v1")]
public interface IInvoiceSoapService
{
    [OperationContract(Action = "urn:accounting:invoices:v1/CreateInvoice", ReplyAction = "urn:accounting:invoices:v1/CreateInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> CreateInvoice(InvoiceInput request);

    [OperationContract(Action = "urn:accounting:invoices:v1/GetInvoiceById", ReplyAction = "urn:accounting:invoices:v1/GetInvoiceByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> GetInvoiceById(EntityKey request);

    [OperationContract(Action = "urn:accounting:invoices:v1/GetInvoices", ReplyAction = "urn:accounting:invoices:v1/GetInvoicesResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedInvoiceView> GetInvoices(InvoiceFilter request);

    [OperationContract(Action = "urn:accounting:invoices:v1/UpdateInvoice", ReplyAction = "urn:accounting:invoices:v1/UpdateInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> UpdateInvoice(InvoiceChange request);

    [OperationContract(Action = "urn:accounting:invoices:v1/DeleteInvoice", ReplyAction = "urn:accounting:invoices:v1/DeleteInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteInvoice(VersionKey request);

    [OperationContract(Action = "urn:accounting:invoices:v1/ApproveInvoice", ReplyAction = "urn:accounting:invoices:v1/ApproveInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> ApproveInvoice(VersionKey request);

    [OperationContract(Action = "urn:accounting:invoices:v1/IssueInvoice", ReplyAction = "urn:accounting:invoices:v1/IssueInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> IssueInvoice(DocumentAction request);

    [OperationContract(Action = "urn:accounting:invoices:v1/CancelInvoice", ReplyAction = "urn:accounting:invoices:v1/CancelInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<InvoiceView> CancelInvoice(DocumentReversal request);

    [OperationContract(Action = "urn:accounting:invoices:v1/GetOutstandingInvoices", ReplyAction = "urn:accounting:invoices:v1/GetOutstandingInvoicesResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedInvoiceView> GetOutstandingInvoices(InvoiceFilter request);

    [OperationContract(Action = "urn:accounting:invoices:v1/GetInvoicesByCustomer", ReplyAction = "urn:accounting:invoices:v1/GetInvoicesByCustomerResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedInvoiceView> GetInvoicesByCustomer(InvoiceFilter request);

    [OperationContract(Action = "urn:accounting:invoices:v1/GetInvoicesBySupplier", ReplyAction = "urn:accounting:invoices:v1/GetInvoicesBySupplierResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedInvoiceView> GetInvoicesBySupplier(InvoiceFilter request);
}

public sealed class InvoiceSoapService(SoapDispatcher dispatcher) : IInvoiceSoapService
{
    public Task<InvoiceView> CreateInvoice(InvoiceInput request) =>
        dispatcher.Send(() => new App.CreateInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<InvoiceView> GetInvoiceById(EntityKey request) =>
        dispatcher.Send(() => new App.GetInvoiceById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedInvoiceView> GetInvoices(InvoiceFilter request) =>
        dispatcher.Send(() => new App.GetInvoices(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<InvoiceView> UpdateInvoice(InvoiceChange request) =>
        dispatcher.Send(() => new App.UpdateInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteInvoice(VersionKey request) =>
        dispatcher.Send(() => new App.DeleteInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<InvoiceView> ApproveInvoice(VersionKey request) =>
        dispatcher.Send(() => new App.ApproveInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<InvoiceView> IssueInvoice(DocumentAction request) =>
        dispatcher.Send(() => new App.IssueInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<InvoiceView> CancelInvoice(DocumentReversal request) =>
        dispatcher.Send(() => new App.CancelInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedInvoiceView> GetOutstandingInvoices(InvoiceFilter request) =>
        dispatcher.Send(() => new App.GetOutstandingInvoices(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedInvoiceView> GetInvoicesByCustomer(InvoiceFilter request) =>
        dispatcher.Send(() => new App.GetInvoicesByCustomer(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedInvoiceView> GetInvoicesBySupplier(InvoiceFilter request) =>
        dispatcher.Send(() => new App.GetInvoicesBySupplier(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
