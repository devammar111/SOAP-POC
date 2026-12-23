using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IPaymentSoapService", Namespace = "urn:accounting:payments:v1")]
public interface IPaymentSoapService
{
    [OperationContract(Action = "urn:accounting:payments:v1/RecordPayment", ReplyAction = "urn:accounting:payments:v1/RecordPaymentResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PaymentView> RecordPayment(PaymentInput request);

    [OperationContract(Action = "urn:accounting:payments:v1/GetPaymentById", ReplyAction = "urn:accounting:payments:v1/GetPaymentByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PaymentView> GetPaymentById(EntityKey request);

    [OperationContract(Action = "urn:accounting:payments:v1/GetPayments", ReplyAction = "urn:accounting:payments:v1/GetPaymentsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedPaymentView> GetPayments(PaymentFilter request);

    [OperationContract(Action = "urn:accounting:payments:v1/GetPaymentsByInvoice", ReplyAction = "urn:accounting:payments:v1/GetPaymentsByInvoiceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedPaymentView> GetPaymentsByInvoice(PaymentFilter request);

    [OperationContract(Action = "urn:accounting:payments:v1/ReversePayment", ReplyAction = "urn:accounting:payments:v1/ReversePaymentResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PaymentView> ReversePayment(PaymentReversal request);
}

public sealed class PaymentSoapService(SoapDispatcher dispatcher) : IPaymentSoapService
{
    public Task<PaymentView> RecordPayment(PaymentInput request) =>
        dispatcher.Send(() => new App.RecordPayment(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PaymentView> GetPaymentById(EntityKey request) =>
        dispatcher.Send(() => new App.GetPaymentById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedPaymentView> GetPayments(PaymentFilter request) =>
        dispatcher.Send(() => new App.GetPayments(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedPaymentView> GetPaymentsByInvoice(PaymentFilter request) =>
        dispatcher.Send(() => new App.GetPaymentsByInvoice(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PaymentView> ReversePayment(PaymentReversal request) =>
        dispatcher.Send(() => new App.ReversePayment(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
