using Accounting.Domain;

namespace Accounting.Application;

internal sealed class LedgerOperations(AccountingWork work)
{
    private IAccountingStore Store => work.Store;

    public async Task<PagedLedgerView> GetLedgerByAccount(LedgerFilter input, CancellationToken ct)
    {
        Rules.Require(input.AccountId is not null, "VALIDATION_ERROR", "An account ID is required.");
        return await GetLedgerEntries(input, ct);
    }

    public async Task<PagedLedgerView> GetLedgerEntries(LedgerFilter input, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        if (input.AccountId is { } account) await FindAccount(account, ct);
        return await Entries(FilterLedger(input), input, ct);
    }

    public Task<BalanceView> GetOpeningBalance(BalanceInput input, CancellationToken ct) => GetAccountBalance(input, ct);
    public Task<BalanceView> GetClosingBalance(BalanceInput input, CancellationToken ct) => GetAccountBalance(input, ct);

    public async Task<BalanceView> GetAccountBalance(BalanceInput input, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        var account = await FindAccount(input.AccountId, ct);
        var sums = await Sums(Store.Read<LedgerEntry>().Where(row => row.AccountId == input.AccountId), input.From, input.To, ct);
        return Balance(account.Id, account.AccountType, await work.Currency("", ct), sums.SingleOrDefault());
    }

    public Task<TrialView> GetReportTrialBalance(DateRange input, CancellationToken ct) => GetTrialBalance(input, ct);

    public async Task<TrialView> GetTrialBalance(DateRange input, CancellationToken ct)
    {
        var lines = await Lines(input.From, input.To, ct);
        return new(await work.Currency("", ct), lines, lines.Sum(row => row.ClosingDebit), lines.Sum(row => row.ClosingCredit));
    }

    public Task<GeneralLedgerView> GetReportGeneralLedger(LedgerFilter input, CancellationToken ct) => GetGeneralLedgerReport(input, ct);

    public async Task<GeneralLedgerView> GetGeneralLedgerReport(LedgerFilter input, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        if (input.AccountId is { } account) await FindAccount(account, ct);
        var baseQuery = FilterLedger(input);
        var page = await Entries(baseQuery, input, ct);
        var sums = (await Sums(baseQuery, input.From, input.To ?? DateOnly.MaxValue, ct)).ToDictionary(row => row.AccountId);
        var currency = await work.Currency("", ct);
        var accounts = Store.Read<Account>();
        if (input.AccountId is { } only) accounts = accounts.Where(row => row.Id == only);
        else
        {
            var ids = sums.Keys.ToArray();
            accounts = accounts.Where(row => ids.Contains(row.Id));
        }
        var details = await Store.List(accounts.OrderBy(row => row.AccountCode), ct);
        return new(page, details.Select(row => Balance(row.Id, row.AccountType, currency, sums.GetValueOrDefault(row.Id))).ToArray());
    }

    public async Task<BalanceSheetView> GetBalanceSheet(AsOf input, CancellationToken ct)
    {
        var all = await Lines(null, input.Date, ct);
        var assets = all.Where(row => row.AccountType == AccountType.Asset).Sum(NetDebit);
        var liabilities = all.Where(row => row.AccountType == AccountType.Liability).Sum(row => -NetDebit(row));
        var equity = all.Where(row => row.AccountType == AccountType.Equity).Sum(row => -NetDebit(row));
        var earnings = all.Where(row => row.AccountType is AccountType.Revenue or AccountType.Expense).Sum(row => -NetDebit(row));
        return new(await work.Currency("", ct), input.Date, assets, liabilities, equity, earnings, liabilities + equity + earnings,
            all.Where(row => row.AccountType is AccountType.Asset or AccountType.Liability or AccountType.Equity).ToArray());
    }

    public async Task<ProfitAndLossView> GetProfitAndLoss(DateRange input, CancellationToken ct)
    {
        var lines = (await Lines(input.From, input.To, ct))
            .Where(row => row.AccountType is AccountType.Revenue or AccountType.Expense).Select(PeriodOnly).ToArray();
        var revenue = lines.Where(row => row.AccountType == AccountType.Revenue).Sum(row => -NetDebit(row));
        var expense = lines.Where(row => row.AccountType == AccountType.Expense).Sum(NetDebit);
        return new(await work.Currency("", ct), input.From, input.To, revenue, expense, revenue - expense, lines);
    }

    public Task<AgingView> GetAccountsReceivableAging(AsOf input, CancellationToken ct) => Aging(input.Date, InvoiceType.Sales, ct);
    public Task<AgingView> GetAccountsPayableAging(AsOf input, CancellationToken ct) => Aging(input.Date, InvoiceType.Purchase, ct);
    public Task<StatementView> GetCustomerStatement(StatementFilter input, CancellationToken ct) => Statement(input, InvoiceType.Sales, ct);
    public Task<StatementView> GetSupplierStatement(StatementFilter input, CancellationToken ct) => Statement(input, InvoiceType.Purchase, ct);

    private async Task<AgingView> Aging(DateOnly date, InvoiceType type, CancellationToken ct)
    {
        AccountingWork.DateBounds(null, date);
        var payments = Store.Read<Payment>().Where(row => row.PaymentDate <= date && (row.ReversedOn == null || row.ReversedOn > date));
        var unpaid = Store.Read<Invoice>().Where(row => row.InvoiceType == type && row.LinkedVoucherId != null
            && row.InvoiceDate <= date && (row.CancelledOn == null || row.CancelledOn > date))
            .Select(row => new
            {
                row.Id, row.CustomerId, row.SupplierId, row.InvoiceNumber, row.DueDate,
                Outstanding = row.TotalAmount - (payments.Where(payment => payment.InvoiceId == row.Id)
                    .Sum(payment => (decimal?)payment.Amount) ?? 0)
            });
        var rows = await Store.List(unpaid.Where(row => row.Outstanding > 0).OrderBy(row => row.DueDate).ThenBy(row => row.Id), ct);
        var lines = rows.Select(row =>
        {
            var days = date.DayNumber - row.DueDate.DayNumber;
            return new AgingLine(row.Id, (row.CustomerId ?? row.SupplierId)!.Value, row.InvoiceNumber, row.DueDate,
                days <= 0 ? row.Outstanding : 0, days is > 0 and <= 30 ? row.Outstanding : 0,
                days is > 30 and <= 60 ? row.Outstanding : 0, days is > 60 and <= 90 ? row.Outstanding : 0,
                days > 90 ? row.Outstanding : 0, row.Outstanding);
        }).ToArray();
        return new(await work.Currency("", ct), lines, lines.Sum(row => row.Outstanding));
    }

    private async Task<StatementView> Statement(StatementFilter input, InvoiceType type, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        var sales = type == InvoiceType.Sales;
        var partyExists = sales
            ? await Store.Any(Store.Read<Customer>().Where(row => row.Id == input.PartyId), ct)
            : await Store.Any(Store.Read<Supplier>().Where(row => row.Id == input.PartyId), ct);
        Rules.Require(partyExists, "RESOURCE_NOT_FOUND", "The requested counterparty was not found.");
        var invoices = Store.Read<Invoice>().Where(row => row.LinkedVoucherId != null && row.InvoiceType == type
            && (sales ? row.CustomerId : row.SupplierId) == input.PartyId);
        var payments = Store.Read<Payment>().Where(row => invoices.Any(invoice => invoice.Id == row.InvoiceId));
        var events = invoices.Select(row => new
            {
                Date = row.InvoiceDate, InvoiceId = row.Id, VoucherId = row.LinkedVoucherId!.Value,
                DocumentNumber = row.InvoiceNumber, EventType = "Invoice", Movement = row.TotalAmount, Order = 1
            })
            .Concat(payments.Select(row => new
            {
                Date = row.PaymentDate, row.InvoiceId, row.VoucherId, DocumentNumber = row.PaymentNumber,
                EventType = "Payment", Movement = -row.Amount, Order = 2
            }))
            .Concat(payments.Where(row => row.ReversedOn != null).Select(row => new
            {
                Date = row.ReversedOn!.Value, row.InvoiceId, VoucherId = row.ReversalVoucherId!.Value,
                DocumentNumber = row.PaymentNumber, EventType = "PaymentReversal", Movement = row.Amount, Order = 3
            }))
            .Concat(invoices.Where(row => row.CancelledOn != null).Select(row => new
            {
                Date = row.CancelledOn!.Value, InvoiceId = row.Id, VoucherId = row.CancellationVoucherId!.Value,
                DocumentNumber = row.InvoiceNumber, EventType = "InvoiceCancellation", Movement = -row.TotalAmount, Order = 4
            }));
        var opening = await Store.First(events.Where(row => row.Date < input.From).GroupBy(_ => 1)
            .Select(group => group.Sum(row => row.Movement)), ct);
        var period = events.Where(row => row.Date >= input.From && row.Date <= input.To);
        var movement = await Store.First(period.GroupBy(_ => 1).Select(group => group.Sum(row => row.Movement)), ct);
        var sorted = period.OrderBy(row => row.Date).ThenBy(row => row.Order).ThenBy(row => row.VoucherId)
            .Select(row => new StatementLine(row.Date, row.InvoiceId, row.VoucherId, row.DocumentNumber, row.EventType, row.Movement));
        var page = await work.Page(sorted, input.Page, input.PageSize, ct);
        return new(input.PartyId, await work.Currency("", ct), opening, opening + movement,
            new(page.Items, page.Page, page.Size, page.Count));
    }

    private async Task<PagedLedgerView> Entries(IQueryable<LedgerEntry> baseQuery, LedgerFilter input, CancellationToken ct)
    {
        if (input.From is { } from) baseQuery = baseQuery.Where(row => row.TransactionDate >= from);
        if (input.To is { } to) baseQuery = baseQuery.Where(row => row.TransactionDate <= to);
        var page = await work.Page(baseQuery.OrderBy(row => row.TransactionDate).ThenBy(row => row.Id),
            input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    private IQueryable<LedgerEntry> FilterLedger(LedgerFilter input)
    {
        var query = Store.Read<LedgerEntry>();
        if (input.AccountId is { } id) query = query.Where(row => row.AccountId == id);
        if (input.VoucherType is { } type) query = query.Where(row => row.VoucherType == type);
        if (!string.IsNullOrWhiteSpace(input.ReferenceNumber)) query = query.Where(row => row.ReferenceNumber == input.ReferenceNumber);
        return query;
    }

    private async Task<TrialLine[]> Lines(DateOnly? from, DateOnly to, CancellationToken ct)
    {
        AccountingWork.DateBounds(from, to);
        var totals = (await Sums(Store.Read<LedgerEntry>(), from, to, ct)).ToDictionary(row => row.AccountId);
        var ids = totals.Keys.ToArray();
        var accounts = await Store.List(Store.Read<Account>().Where(row => ids.Contains(row.Id)).OrderBy(row => row.AccountCode), ct);
        return accounts.Select(account =>
        {
            var sums = totals[account.Id];
            var net = sums.Open + sums.Debit - sums.Credit;
            return new TrialLine(account.Id, account.AccountCode, account.AccountName, account.AccountType, sums.Open,
                sums.Debit, sums.Credit, Math.Max(net, 0), Math.Max(-net, 0));
        }).ToArray();
    }

    private Task<LedgerTotals[]> Sums(IQueryable<LedgerEntry> query, DateOnly? from, DateOnly to, CancellationToken ct) =>
        Store.List(query.Where(row => row.TransactionDate <= to).GroupBy(row => row.AccountId).Select(group =>
            new LedgerTotals(group.Key,
                group.Sum(row => from != null && row.TransactionDate < from ? row.DebitAmount - row.CreditAmount : 0),
                group.Sum(row => from == null || row.TransactionDate >= from ? row.DebitAmount : 0),
                group.Sum(row => from == null || row.TransactionDate >= from ? row.CreditAmount : 0))), ct);

    private Task<Account> FindAccount(Guid id, CancellationToken ct) =>
        work.Find(Store.Read<Account>().Where(account => account.Id == id), ct);

    private static BalanceView Balance(Guid id, AccountType type, string currency, LedgerTotals? sums)
    {
        var sign = type is AccountType.Asset or AccountType.Expense ? 1 : -1;
        var opening = sums?.Open ?? 0;
        var debit = sums?.Debit ?? 0;
        var credit = sums?.Credit ?? 0;
        return new(id, currency, sign * opening, debit, credit, sign * (opening + debit - credit));
    }

    private static TrialLine PeriodOnly(TrialLine line)
    {
        var net = line.PeriodDebit - line.PeriodCredit;
        return line with { OpeningBalance = 0, ClosingDebit = Math.Max(net, 0), ClosingCredit = Math.Max(-net, 0) };
    }

    private static decimal NetDebit(TrialLine line) => line.ClosingDebit - line.ClosingCredit;

    private static LedgerView View(LedgerEntry entry) => new(entry.Id, entry.OrganizationId, entry.AccountId,
        entry.VoucherId, entry.VoucherEntryId, entry.VoucherType, entry.TransactionDate, entry.ReferenceNumber, entry.Description,
        entry.DebitAmount, entry.CreditAmount, entry.CurrencyCode, entry.CreatedAt, entry.CreatedBy);

    private sealed record LedgerTotals(Guid AccountId, decimal Open, decimal Debit, decimal Credit);
}
