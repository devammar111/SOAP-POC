using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "ISupplierSoapService", Namespace = "urn:accounting:suppliers:v1")]
public interface ISupplierSoapService
{
    [OperationContract(Action = "urn:accounting:suppliers:v1/CreateSupplier", ReplyAction = "urn:accounting:suppliers:v1/CreateSupplierResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> CreateSupplier(PartyInput request);

    [OperationContract(Action = "urn:accounting:suppliers:v1/GetSupplierById", ReplyAction = "urn:accounting:suppliers:v1/GetSupplierByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> GetSupplierById(EntityKey request);

    [OperationContract(Action = "urn:accounting:suppliers:v1/GetSuppliers", ReplyAction = "urn:accounting:suppliers:v1/GetSuppliersResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedPartyView> GetSuppliers(PageInput request);

    [OperationContract(Action = "urn:accounting:suppliers:v1/UpdateSupplier", ReplyAction = "urn:accounting:suppliers:v1/UpdateSupplierResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> UpdateSupplier(PartyChange request);

    [OperationContract(Action = "urn:accounting:suppliers:v1/DeleteSupplier", ReplyAction = "urn:accounting:suppliers:v1/DeleteSupplierResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteSupplier(EntityKey request);
}

public sealed class SupplierSoapService(SoapDispatcher dispatcher) : ISupplierSoapService
{
    public Task<PartyView> CreateSupplier(PartyInput request) =>
        dispatcher.Send(() => new App.CreateSupplier(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PartyView> GetSupplierById(EntityKey request) =>
        dispatcher.Send(() => new App.GetSupplierById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedPartyView> GetSuppliers(PageInput request) =>
        dispatcher.Send(() => new App.GetSuppliers(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PartyView> UpdateSupplier(PartyChange request) =>
        dispatcher.Send(() => new App.UpdateSupplier(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteSupplier(EntityKey request) =>
        dispatcher.Send(() => new App.DeleteSupplier(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
