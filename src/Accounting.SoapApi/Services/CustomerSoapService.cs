using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "ICustomerSoapService", Namespace = "urn:accounting:customers:v1")]
public interface ICustomerSoapService
{
    [OperationContract(Action = "urn:accounting:customers:v1/CreateCustomer", ReplyAction = "urn:accounting:customers:v1/CreateCustomerResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> CreateCustomer(PartyInput request);

    [OperationContract(Action = "urn:accounting:customers:v1/GetCustomerById", ReplyAction = "urn:accounting:customers:v1/GetCustomerByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> GetCustomerById(EntityKey request);

    [OperationContract(Action = "urn:accounting:customers:v1/GetCustomers", ReplyAction = "urn:accounting:customers:v1/GetCustomersResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedPartyView> GetCustomers(PageInput request);

    [OperationContract(Action = "urn:accounting:customers:v1/UpdateCustomer", ReplyAction = "urn:accounting:customers:v1/UpdateCustomerResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PartyView> UpdateCustomer(PartyChange request);

    [OperationContract(Action = "urn:accounting:customers:v1/DeleteCustomer", ReplyAction = "urn:accounting:customers:v1/DeleteCustomerResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteCustomer(EntityKey request);
}

public sealed class CustomerSoapService(SoapDispatcher dispatcher) : ICustomerSoapService
{
    public Task<PartyView> CreateCustomer(PartyInput request) =>
        dispatcher.Send(() => new App.CreateCustomer(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PartyView> GetCustomerById(EntityKey request) =>
        dispatcher.Send(() => new App.GetCustomerById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedPartyView> GetCustomers(PageInput request) =>
        dispatcher.Send(() => new App.GetCustomers(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PartyView> UpdateCustomer(PartyChange request) =>
        dispatcher.Send(() => new App.UpdateCustomer(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteCustomer(EntityKey request) =>
        dispatcher.Send(() => new App.DeleteCustomer(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
