using MediatR;

namespace Accounting.Application;

public sealed record GetLedgerByAccount(LedgerFilter Input) : IQuery<PagedLedgerView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetLedgerEntries(LedgerFilter Input) : IQuery<PagedLedgerView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccountBalance(BalanceInput Input) : IQuery<BalanceView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetOpeningBalance(BalanceInput Input) : IQuery<BalanceView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetClosingBalance(BalanceInput Input) : IQuery<BalanceView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetTrialBalance(DateRange Input) : IQuery<TrialView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetGeneralLedgerReport(LedgerFilter Input) : IQuery<GeneralLedgerView>
{
    public string Permission => "Ledger.Read";
    object IOperation.Input => Input;
}

public sealed record GetBalanceSheet(AsOf Input) : IQuery<BalanceSheetView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetProfitAndLoss(DateRange Input) : IQuery<ProfitAndLossView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccountsReceivableAging(AsOf Input) : IQuery<AgingView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccountsPayableAging(AsOf Input) : IQuery<AgingView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetCustomerStatement(StatementFilter Input) : IQuery<StatementView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetSupplierStatement(StatementFilter Input) : IQuery<StatementView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetReportTrialBalance(DateRange Input) : IQuery<TrialView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

public sealed record GetReportGeneralLedger(LedgerFilter Input) : IQuery<GeneralLedgerView>
{
    public string Permission => "Reports.Read";
    object IOperation.Input => Input;
}

internal sealed class LedgerHandlers(LedgerOperations operations) :
    IRequestHandler<GetLedgerByAccount, PagedLedgerView>,
    IRequestHandler<GetLedgerEntries, PagedLedgerView>,
    IRequestHandler<GetAccountBalance, BalanceView>,
    IRequestHandler<GetOpeningBalance, BalanceView>,
    IRequestHandler<GetClosingBalance, BalanceView>,
    IRequestHandler<GetTrialBalance, TrialView>,
    IRequestHandler<GetGeneralLedgerReport, GeneralLedgerView>,
    IRequestHandler<GetBalanceSheet, BalanceSheetView>,
    IRequestHandler<GetProfitAndLoss, ProfitAndLossView>,
    IRequestHandler<GetAccountsReceivableAging, AgingView>,
    IRequestHandler<GetAccountsPayableAging, AgingView>,
    IRequestHandler<GetCustomerStatement, StatementView>,
    IRequestHandler<GetSupplierStatement, StatementView>,
    IRequestHandler<GetReportTrialBalance, TrialView>,
    IRequestHandler<GetReportGeneralLedger, GeneralLedgerView>
{
    public Task<PagedLedgerView> Handle(GetLedgerByAccount request, CancellationToken cancellationToken) =>
        operations.GetLedgerByAccount(request.Input, cancellationToken);

    public Task<PagedLedgerView> Handle(GetLedgerEntries request, CancellationToken cancellationToken) =>
        operations.GetLedgerEntries(request.Input, cancellationToken);

    public Task<BalanceView> Handle(GetAccountBalance request, CancellationToken cancellationToken) =>
        operations.GetAccountBalance(request.Input, cancellationToken);

    public Task<BalanceView> Handle(GetOpeningBalance request, CancellationToken cancellationToken) =>
        operations.GetOpeningBalance(request.Input, cancellationToken);

    public Task<BalanceView> Handle(GetClosingBalance request, CancellationToken cancellationToken) =>
        operations.GetClosingBalance(request.Input, cancellationToken);

    public Task<TrialView> Handle(GetTrialBalance request, CancellationToken cancellationToken) =>
        operations.GetTrialBalance(request.Input, cancellationToken);

    public Task<GeneralLedgerView> Handle(GetGeneralLedgerReport request, CancellationToken cancellationToken) =>
        operations.GetGeneralLedgerReport(request.Input, cancellationToken);

    public Task<BalanceSheetView> Handle(GetBalanceSheet request, CancellationToken cancellationToken) =>
        operations.GetBalanceSheet(request.Input, cancellationToken);

    public Task<ProfitAndLossView> Handle(GetProfitAndLoss request, CancellationToken cancellationToken) =>
        operations.GetProfitAndLoss(request.Input, cancellationToken);

    public Task<AgingView> Handle(GetAccountsReceivableAging request, CancellationToken cancellationToken) =>
        operations.GetAccountsReceivableAging(request.Input, cancellationToken);

    public Task<AgingView> Handle(GetAccountsPayableAging request, CancellationToken cancellationToken) =>
        operations.GetAccountsPayableAging(request.Input, cancellationToken);

    public Task<StatementView> Handle(GetCustomerStatement request, CancellationToken cancellationToken) =>
        operations.GetCustomerStatement(request.Input, cancellationToken);

    public Task<StatementView> Handle(GetSupplierStatement request, CancellationToken cancellationToken) =>
        operations.GetSupplierStatement(request.Input, cancellationToken);

    public Task<TrialView> Handle(GetReportTrialBalance request, CancellationToken cancellationToken) =>
        operations.GetReportTrialBalance(request.Input, cancellationToken);

    public Task<GeneralLedgerView> Handle(GetReportGeneralLedger request, CancellationToken cancellationToken) =>
        operations.GetReportGeneralLedger(request.Input, cancellationToken);
}
