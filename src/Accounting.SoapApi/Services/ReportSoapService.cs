using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IReportSoapService", Namespace = "urn:accounting:reports:v1")]
public interface IReportSoapService
{
    [OperationContract(Action = "urn:accounting:reports:v1/GetBalanceSheet", ReplyAction = "urn:accounting:reports:v1/GetBalanceSheetResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<BalanceSheetView> GetBalanceSheet(AsOf request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetProfitAndLoss", ReplyAction = "urn:accounting:reports:v1/GetProfitAndLossResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<ProfitAndLossView> GetProfitAndLoss(DateRange request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetAccountsReceivableAging", ReplyAction = "urn:accounting:reports:v1/GetAccountsReceivableAgingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<AgingView> GetAccountsReceivableAging(AsOf request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetAccountsPayableAging", ReplyAction = "urn:accounting:reports:v1/GetAccountsPayableAgingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<AgingView> GetAccountsPayableAging(AsOf request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetCustomerStatement", ReplyAction = "urn:accounting:reports:v1/GetCustomerStatementResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<StatementView> GetCustomerStatement(StatementFilter request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetSupplierStatement", ReplyAction = "urn:accounting:reports:v1/GetSupplierStatementResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<StatementView> GetSupplierStatement(StatementFilter request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetReportTrialBalance", ReplyAction = "urn:accounting:reports:v1/GetReportTrialBalanceResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<TrialView> GetReportTrialBalance(DateRange request);

    [OperationContract(Action = "urn:accounting:reports:v1/GetReportGeneralLedger", ReplyAction = "urn:accounting:reports:v1/GetReportGeneralLedgerResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<GeneralLedgerView> GetReportGeneralLedger(LedgerFilter request);
}

public sealed class ReportSoapService(SoapDispatcher dispatcher) : IReportSoapService
{
    public Task<BalanceSheetView> GetBalanceSheet(AsOf request) =>
        dispatcher.Send(() => new App.GetBalanceSheet(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<ProfitAndLossView> GetProfitAndLoss(DateRange request) =>
        dispatcher.Send(() => new App.GetProfitAndLoss(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<AgingView> GetAccountsReceivableAging(AsOf request) =>
        dispatcher.Send(() => new App.GetAccountsReceivableAging(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<AgingView> GetAccountsPayableAging(AsOf request) =>
        dispatcher.Send(() => new App.GetAccountsPayableAging(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<StatementView> GetCustomerStatement(StatementFilter request) =>
        dispatcher.Send(() => new App.GetCustomerStatement(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<StatementView> GetSupplierStatement(StatementFilter request) =>
        dispatcher.Send(() => new App.GetSupplierStatement(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<TrialView> GetReportTrialBalance(DateRange request) =>
        dispatcher.Send(() => new App.GetReportTrialBalance(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<GeneralLedgerView> GetReportGeneralLedger(LedgerFilter request) =>
        dispatcher.Send(() => new App.GetReportGeneralLedger(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
