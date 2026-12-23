using Accounting.Domain;
using Xunit;

namespace Accounting.UnitTests;

public sealed class AccountingRulesTests
{
    private static readonly Guid Org = Guid.NewGuid();
    private static readonly Guid Creator = Guid.NewGuid();
    private static readonly Guid Approver = Guid.NewGuid();
    private static readonly Guid Account = Guid.NewGuid();
    private static readonly Guid Offset = Guid.NewGuid();
    private static readonly DateOnly Date = new(2026, 7, 1);
    private static readonly DateTime Now = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(100, 99)]
    [InlineData(100, 0)]
    [InlineData(0, 0)]
    public void Submit_requires_at_least_two_balanced_positive_entries(int debit, int credit)
    {
        var entries = new List<EntryInput>();
        if (debit > 0) entries.Add(new(Account, debit, 0, null, null));
        if (credit > 0) entries.Add(new(Offset, 0, credit, null, null));
        var voucher = NewVoucher(entries);
        Fault("UNBALANCED_VOUCHER", () => voucher.Submit(Creator, Now));
        Assert.Equal(VoucherStatus.Draft, voucher.Status);
    }

    [Theory]
    [InlineData(1, 1, "INVALID_ACCOUNT")]
    [InlineData(0, 0, "INVALID_ACCOUNT")]
    [InlineData(-1, 0, "VALIDATION_ERROR")]
    [InlineData(0, -1, "VALIDATION_ERROR")]
    public void Invalid_voucher_entry_is_rejected(int debit, int credit, string fault) =>
        Fault(fault, () => NewVoucher([new(Account, debit, credit, null, null)]));

    [Fact]
    public void Approval_requires_another_user_and_posting_appends_one_entry_per_line()
    {
        var voucher = Balanced();
        var version = voucher.ConcurrencyVersion;
        Fault("INVALID_VOUCHER_STATUS", () => voucher.Post(Approver, Now));
        voucher.Submit(Creator, Now);
        Assert.NotEqual(version, voucher.ConcurrencyVersion);
        Fault("FORBIDDEN", () => voucher.Approve(Creator, Now));
        voucher.Approve(Approver, Now);
        var ledger = voucher.Post(Approver, Now);
        Assert.Equal(VoucherStatus.Posted, voucher.Status);
        Assert.Equal(Approver, voucher.ApprovedBy);
        Assert.Equal(2, ledger.Count);
        Assert.Equal(50, ledger.Sum(row => row.DebitAmount));
        Assert.Equal(50, ledger.Sum(row => row.CreditAmount));
        Assert.All(ledger, line => Assert.Equal(voucher.Id, line.VoucherId));
        Fault("DUPLICATE_TRANSACTION", () => voucher.Post(Approver, Now));
        Fault("INVALID_VOUCHER_STATUS", voucher.EnsureDraft);
        Fault("CONCURRENCY_CONFLICT", () => Rules.CheckVersion(voucher.ConcurrencyVersion, version));
    }

    [Fact]
    public void Reversal_changes_original_status_and_reverses_each_ledger_amount()
    {
        var original = Balanced();
        original.Submit(Creator, Now);
        original.Approve(Approver, Now);
        var initial = original.Post(Approver, Now).ToDictionary(row => row.AccountId);
        var reversing = new Voucher(Org, "V-JOURNAL-00000002", VoucherType.Journal, Date.AddDays(1), "PKR", null, null,
            original.Entries.Select(line => new EntryInput(line.AccountId, line.CreditAmount, line.DebitAmount, null, null)),
            Approver, Now, original.Id);
        reversing.ApproveFromAccountingWorkflow(Approver, Now);
        foreach (var row in reversing.Post(Approver, Now))
        {
            Assert.Equal(initial[row.AccountId].DebitAmount, row.CreditAmount);
            Assert.Equal(initial[row.AccountId].CreditAmount, row.DebitAmount);
        }
        original.MarkReversed(Approver, Now);
        Assert.Equal(VoucherStatus.Reversed, original.Status);
        Assert.Equal(original.Id, reversing.ReversalOfVoucherId);
    }

    [Fact]
    public void Invoice_computes_discount_tax_and_total_by_line()
    {
        var invoice = NewInvoice();
        Assert.Equal(200m, invoice.SubTotal);
        Assert.Equal(10m, invoice.DiscountAmount);
        Assert.Equal(34.2m, invoice.TaxAmount);
        Assert.Equal(224.2m, invoice.TotalAmount);
        Fault("FORBIDDEN", () => invoice.Approve(Creator, Now));
        Fault("INVALID_INVOICE_STATUS", () => invoice.Issue(Guid.NewGuid(), Account, Approver, Now));
        invoice.Approve(Approver, Now);
        invoice.Issue(Guid.NewGuid(), Account, Approver, Now);
        Fault("INVALID_INVOICE_STATUS", invoice.EnsureDraft);
    }

    [Fact]
    public void Invoice_supports_partial_full_and_reversing_payments_and_requires_clearing_them_before_cancellation()
    {
        var invoice = NewInvoice();
        invoice.Approve(Approver, Now);
        invoice.Issue(Guid.NewGuid(), Account, Approver, Now);
        invoice.ApplyPayment(100m, Approver, Now);
        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        Assert.Equal(124.2m, invoice.OutstandingAmount);
        Fault("PAYMENT_EXCEEDS_OUTSTANDING_AMOUNT", () => invoice.ApplyPayment(125, Approver, Now));
        Fault("INVALID_INVOICE_STATUS", () => invoice.Cancel(Guid.NewGuid(), Date, Approver, Now));
        invoice.ApplyPayment(124.2m, Approver, Now);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        invoice.ReversePayment(224.2m, Approver, Now);
        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        invoice.Cancel(Guid.NewGuid(), Date, Approver, Now);
        Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
        Assert.Equal(0, invoice.OutstandingAmount);
    }

    [Fact]
    public void Money_is_checked_at_numeric_19_4_precision()
    {
        Assert.Equal(1.0001m, Rules.Round(1.00005m));
        Fault("VALIDATION_ERROR", () => Rules.Amount(1.00001m));
        Fault("VALIDATION_ERROR", () => Rules.Amount(Rules.MaxAmount + 0.0001m));
        Fault("VALIDATION_ERROR", () => new AccountingSettings(Org, "USD"));
    }

    private static Voucher Balanced() => NewVoucher([new(Account, 50, 0, null, null), new(Offset, 0, 50, null, null)]);
    private static Voucher NewVoucher(IEnumerable<EntryInput> entries) =>
        new(Org, "V-JOURNAL-00000001", VoucherType.Journal, Date, "PKR", null, null, entries, Creator, Now);
    private static Invoice NewInvoice() => new(Org, "INV-SALES-00000001", InvoiceType.Sales, Guid.NewGuid(), Date,
        Date.AddDays(30), "PKR", null, null, [new("ITEM", "Services", 2, 100, 10, 18, Account)], Creator, Now);
    private static void Fault(string code, Action action) => Assert.Equal(code, Assert.Throws<AccountingException>(action).Code);
}
