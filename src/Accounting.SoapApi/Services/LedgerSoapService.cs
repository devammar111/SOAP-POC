using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "ILedgerSoapService", Namespace = "urn:accounting:ledger:v1")]
public interface ILedgerSoapService
{
    [OperationContract(Action = "urn:accounting:ledger:v1/GetLedgerByAccount", ReplyAction = "urn:accounting:ledger:v1/GetLedgerByAccountResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedLedgerView> GetLedgerByAccount(LedgerFilter request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetLedgerEntries", ReplyAction = "urn:accounting:ledger:v1/GetLedgerEntriesResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedLedgerView> GetLedgerEntries(LedgerFilter request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetAccountBalance", ReplyAction = "urn:accounting:ledger:v1/GetAccountBalanceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<BalanceView> GetAccountBalance(BalanceInput request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetOpeningBalance", ReplyAction = "urn:accounting:ledger:v1/GetOpeningBalanceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<BalanceView> GetOpeningBalance(BalanceInput request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetClosingBalance", ReplyAction = "urn:accounting:ledger:v1/GetClosingBalanceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<BalanceView> GetClosingBalance(BalanceInput request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetTrialBalance", ReplyAction = "urn:accounting:ledger:v1/GetTrialBalanceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<TrialView> GetTrialBalance(DateRange request);

    [OperationContract(Action = "urn:accounting:ledger:v1/GetGeneralLedgerReport", ReplyAction = "urn:accounting:ledger:v1/GetGeneralLedgerReportResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<GeneralLedgerView> GetGeneralLedgerReport(LedgerFilter request);
}

public sealed class LedgerSoapService(SoapDispatcher dispatcher) : ILedgerSoapService
{
    public Task<PagedLedgerView> GetLedgerByAccount(LedgerFilter request) =>
        dispatcher.Send(() => new App.GetLedgerByAccount(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedLedgerView> GetLedgerEntries(LedgerFilter request) =>
        dispatcher.Send(() => new App.GetLedgerEntries(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<BalanceView> GetAccountBalance(BalanceInput request) =>
        dispatcher.Send(() => new App.GetAccountBalance(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<BalanceView> GetOpeningBalance(BalanceInput request) =>
        dispatcher.Send(() => new App.GetOpeningBalance(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<BalanceView> GetClosingBalance(BalanceInput request) =>
        dispatcher.Send(() => new App.GetClosingBalance(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<TrialView> GetTrialBalance(DateRange request) =>
        dispatcher.Send(() => new App.GetTrialBalance(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<GeneralLedgerView> GetGeneralLedgerReport(LedgerFilter request) =>
        dispatcher.Send(() => new App.GetGeneralLedgerReport(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
