using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IAccountingPeriodSoapService", Namespace = "urn:accounting:periods:v1")]
public interface IAccountingPeriodSoapService
{
    [OperationContract(Action = "urn:accounting:periods:v1/CreateAccountingPeriod", ReplyAction = "urn:accounting:periods:v1/CreateAccountingPeriodResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PeriodView> CreateAccountingPeriod(PeriodInput request);

    [OperationContract(Action = "urn:accounting:periods:v1/GetAccountingPeriodById", ReplyAction = "urn:accounting:periods:v1/GetAccountingPeriodByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PeriodView> GetAccountingPeriodById(EntityKey request);

    [OperationContract(Action = "urn:accounting:periods:v1/GetAccountingPeriods", ReplyAction = "urn:accounting:periods:v1/GetAccountingPeriodsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedPeriodView> GetAccountingPeriods(PageInput request);

    [OperationContract(Action = "urn:accounting:periods:v1/UpdateAccountingPeriod", ReplyAction = "urn:accounting:periods:v1/UpdateAccountingPeriodResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PeriodView> UpdateAccountingPeriod(PeriodChange request);

    [OperationContract(Action = "urn:accounting:periods:v1/DeleteAccountingPeriod", ReplyAction = "urn:accounting:periods:v1/DeleteAccountingPeriodResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteAccountingPeriod(EntityKey request);
}

public sealed class AccountingPeriodSoapService(SoapDispatcher dispatcher) : IAccountingPeriodSoapService
{
    public Task<PeriodView> CreateAccountingPeriod(PeriodInput request) =>
        dispatcher.Send(() => new App.CreateAccountingPeriod(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PeriodView> GetAccountingPeriodById(EntityKey request) =>
        dispatcher.Send(() => new App.GetAccountingPeriodById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedPeriodView> GetAccountingPeriods(PageInput request) =>
        dispatcher.Send(() => new App.GetAccountingPeriods(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PeriodView> UpdateAccountingPeriod(PeriodChange request) =>
        dispatcher.Send(() => new App.UpdateAccountingPeriod(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteAccountingPeriod(EntityKey request) =>
        dispatcher.Send(() => new App.DeleteAccountingPeriod(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
