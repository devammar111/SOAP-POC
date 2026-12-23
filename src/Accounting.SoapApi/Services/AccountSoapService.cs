using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IAccountSoapService", Namespace = "urn:accounting:accounts:v1")]
public interface IAccountSoapService
{
    [OperationContract(Action = "urn:accounting:accounts:v1/CreateAccount", ReplyAction = "urn:accounting:accounts:v1/CreateAccountResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<AccountView> CreateAccount(AccountInput request);

    [OperationContract(Action = "urn:accounting:accounts:v1/GetAccountById", ReplyAction = "urn:accounting:accounts:v1/GetAccountByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<AccountView> GetAccountById(EntityKey request);

    [OperationContract(Action = "urn:accounting:accounts:v1/GetAccounts", ReplyAction = "urn:accounting:accounts:v1/GetAccountsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedAccountView> GetAccounts(AccountFilter request);

    [OperationContract(Action = "urn:accounting:accounts:v1/UpdateAccount", ReplyAction = "urn:accounting:accounts:v1/UpdateAccountResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<AccountView> UpdateAccount(AccountChange request);

    [OperationContract(Action = "urn:accounting:accounts:v1/DeleteAccount", ReplyAction = "urn:accounting:accounts:v1/DeleteAccountResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteAccount(EntityKey request);
}

public sealed class AccountSoapService(SoapDispatcher dispatcher) : IAccountSoapService
{
    public Task<AccountView> CreateAccount(AccountInput request) =>
        dispatcher.Send(() => new App.CreateAccount(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<AccountView> GetAccountById(EntityKey request) =>
        dispatcher.Send(() => new App.GetAccountById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedAccountView> GetAccounts(AccountFilter request) =>
        dispatcher.Send(() => new App.GetAccounts(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<AccountView> UpdateAccount(AccountChange request) =>
        dispatcher.Send(() => new App.UpdateAccount(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteAccount(EntityKey request) =>
        dispatcher.Send(() => new App.DeleteAccount(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
