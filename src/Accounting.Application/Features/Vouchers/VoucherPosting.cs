using Accounting.Domain;

namespace Accounting.Application;

internal sealed class VoucherPosting(AccountingWork work)
{
    private IAccountingStore Store => work.Store;

    public async Task<Voucher> New(VoucherType type, DateOnly date, string currency, string? reference, string? description,
        EntryInput[] entries, CancellationToken ct, Guid? reversalOf = null)
    {
        await ValidateAccounts(entries.Select(entry => entry.AccountId), _ => true, ct);
        var number = await work.Number($"V-{Rules.Defined(type).ToString().ToUpperInvariant()}", ct);
        var voucher = new Voucher(work.Org, number, type, date, currency, reference, description, entries, work.User,
            work.Now, reversalOf);
        Store.Add(voucher);
        return voucher;
    }

    public async Task ValidateAccounts(IEnumerable<Guid> ids, Func<Account, bool> allowed, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToArray();
        if (distinct.Length == 0) return;
        var accounts = await Store.List(Store.Read<Account>().Where(account => distinct.Contains(account.Id)
            && account.IsActive && account.IsPostingAccount), ct);
        Rules.Require(accounts.Length == distinct.Length && accounts.All(allowed), "INVALID_ACCOUNT",
            "Every entry must use a suitable active posting account in this organization.");
    }

    public async Task Post(Voucher voucher, CancellationToken ct)
    {
        var prior = voucher.Status;
        var date = voucher.VoucherDate;
        Rules.Require(await Store.Any(Store.Read<AccountingPeriod>().Where(period => !period.IsClosed
            && period.StartDate <= date && period.EndDate >= date), ct), "ACCOUNTING_PERIOD_CLOSED",
            "The transaction date must be inside an open accounting period.");
        await ValidateAccounts(voucher.Entries.Select(entry => entry.AccountId), _ => true, ct);
        foreach (var row in voucher.Post(work.User, work.Now)) Store.Add(row);
        work.Audit(nameof(Voucher), voucher.Id, "Post", new { Status = prior },
            new { voucher.Status, voucher.TotalDebit, voucher.TotalCredit });
    }

    public async Task<Voucher> Automatic(VoucherType type, DateOnly date, string currency, string reference, string description,
        EntryInput[] entries, CancellationToken ct, Guid? reversalOf = null)
    {
        var voucher = await New(type, date, currency, reference, description, entries, ct, reversalOf);
        voucher.ApproveFromAccountingWorkflow(work.User, work.Now);
        work.Audit(nameof(Voucher), voucher.Id, "WorkflowApproval", new { Status = VoucherStatus.Draft }, new { voucher.Status });
        await Post(voucher, ct);
        return voucher;
    }

    public async Task<Voucher> Reverse(Voucher original, DateOnly date, CancellationToken ct)
    {
        Rules.Require(date >= original.VoucherDate, "VALIDATION_ERROR", "A reversal cannot predate the original voucher.");
        var reversal = await Automatic(original.VoucherType, date, original.CurrencyCode,
            original.ReferenceNumber, $"Reversal of {original.VoucherNumber}", original.Entries
                .Select(entry => new EntryInput(entry.AccountId, entry.CreditAmount, entry.DebitAmount,
                    $"Reversal of {original.VoucherNumber}", entry.ReferenceNumber)).ToArray(), ct, original.Id);
        original.MarkReversed(work.User, work.Now);
        work.Audit(nameof(Voucher), original.Id, "Reverse", new { Status = VoucherStatus.Posted },
            new { original.Status, ReversalVoucherId = reversal.Id });
        return reversal;
    }
}
