namespace Accounting.Domain;

public record EntryInput(Guid AccountId, decimal DebitAmount, decimal CreditAmount, string? Description, string? ReferenceNumber);

public sealed class Voucher : AuditedRecord
{
    private readonly List<VoucherEntry> _entries = [];
    private Voucher() { }

    public Voucher(Guid organizationId, string number, VoucherType type, DateOnly date, string currency,
        string? reference, string? description, IEnumerable<EntryInput> entries, Guid user, DateTime now,
        Guid? reversalOf = null)
    {
        OrganizationId = organizationId;
        VoucherNumber = number;
        CurrencyCode = currency;
        CreatedAt = now;
        CreatedBy = user;
        ReversalOfVoucherId = reversalOf;
        Replace(type, date, reference, description, entries, user, now);
        UpdatedAt = null;
        UpdatedBy = null;
    }

    public string VoucherNumber { get; private init; } = "";
    public VoucherType VoucherType { get; private set; }
    public DateOnly VoucherDate { get; private set; }
    public string ReferenceNumber { get; private set; } = "";
    public string Description { get; private set; } = "";
    public VoucherStatus Status { get; private set; }
    public decimal TotalDebit { get; private set; }
    public decimal TotalCredit { get; private set; }
    public string CurrencyCode { get; private init; } = "";
    public DateTime? ApprovedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public Guid? PostedBy { get; private set; }
    public Guid? ReversalOfVoucherId { get; private init; }
    public Guid ConcurrencyVersion { get; private set; }
    public IReadOnlyCollection<VoucherEntry> Entries => _entries.AsReadOnly();

    public void EnsureDraft() =>
        Rules.Require(Status == VoucherStatus.Draft, "INVALID_VOUCHER_STATUS", "Only draft vouchers can be changed.");

    public void Replace(VoucherType type, DateOnly date, string? reference, string? description,
        IEnumerable<EntryInput> entries, Guid user, DateTime now)
    {
        EnsureDraft();
        Rules.Require(date != default, "VALIDATION_ERROR", "A voucher date is required.");
        var lines = entries.Select(entry => new VoucherEntry(OrganizationId, Id, entry)).ToList();
        Rules.Require(lines.Count <= 500, "VALIDATION_ERROR", "A voucher supports at most 500 entries.");
        VoucherType = Rules.Defined(type);
        VoucherDate = date;
        ReferenceNumber = Rules.Text(reference, 100);
        Description = Rules.Text(description, 1000);
        TotalDebit = Rules.Amount(lines.Sum(entry => entry.DebitAmount));
        TotalCredit = Rules.Amount(lines.Sum(entry => entry.CreditAmount));
        _entries.Clear();
        _entries.AddRange(lines);
        Changed(user, now);
    }

    public void Submit(Guid user, DateTime now)
    {
        EnsureDraft();
        EnsureBalanced();
        Status = VoucherStatus.PendingApproval;
        Changed(user, now);
    }

    public void Approve(Guid user, DateTime now)
    {
        EnsurePending();
        Rules.DifferentApprover(CreatedBy, user);
        ApproveInternal(user, now);
    }

    public void Reject(Guid user, DateTime now)
    {
        EnsurePending();
        Rules.DifferentApprover(CreatedBy, user);
        Status = VoucherStatus.Rejected;
        Changed(user, now);
    }

    public void ApproveFromAccountingWorkflow(Guid user, DateTime now)
    {
        EnsureDraft();
        ApproveInternal(user, now);
    }

    public IReadOnlyList<LedgerEntry> Post(Guid user, DateTime now)
    {
        Rules.Require(Status != VoucherStatus.Posted && Status != VoucherStatus.Reversed,
            "DUPLICATE_TRANSACTION", "This voucher was already posted.");
        Rules.Require(Status == VoucherStatus.Approved, "INVALID_VOUCHER_STATUS", "Posting requires an approved voucher.");
        EnsureBalanced();
        Status = VoucherStatus.Posted;
        PostedAt = now;
        PostedBy = user;
        Changed(user, now);
        return _entries.Select(entry => new LedgerEntry(this, entry, user, now)).ToArray();
    }

    public void MarkReversed(Guid user, DateTime now)
    {
        Rules.Require(Status == VoucherStatus.Posted && ReversalOfVoucherId is null, "INVALID_VOUCHER_STATUS",
            "Reversal requires an original posted voucher.");
        Status = VoucherStatus.Reversed;
        Changed(user, now);
    }

    private void EnsurePending() => Rules.Require(Status == VoucherStatus.PendingApproval,
        "INVALID_VOUCHER_STATUS", "This operation requires a voucher pending approval.");

    private void EnsureBalanced() => Rules.Require(_entries.Count >= 2 && TotalDebit > 0 && TotalDebit == TotalCredit,
        "UNBALANCED_VOUCHER", "A voucher requires at least two entries and equal, positive debit and credit totals.");

    private void ApproveInternal(Guid user, DateTime now)
    {
        EnsureBalanced();
        Status = VoucherStatus.Approved;
        ApprovedBy = user;
        ApprovedAt = now;
        Changed(user, now);
    }

    private void Changed(Guid user, DateTime now)
    {
        ConcurrencyVersion = Guid.NewGuid();
        Touch(user, now);
    }
}

public sealed class VoucherEntry : ITenantRecord
{
    private VoucherEntry() { }

    internal VoucherEntry(Guid org, Guid voucherId, EntryInput input)
    {
        OrganizationId = org;
        VoucherId = voucherId;
        AccountId = input.AccountId;
        DebitAmount = Rules.Amount(input.DebitAmount);
        CreditAmount = Rules.Amount(input.CreditAmount);
        Rules.Require(AccountId != Guid.Empty && (DebitAmount > 0) != (CreditAmount > 0),
            "INVALID_ACCOUNT", "An entry requires an account and exactly one positive debit or credit amount.");
        Description = Rules.Text(input.Description, 1000);
        ReferenceNumber = Rules.Text(input.ReferenceNumber, 100);
    }

    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; }
    public Guid VoucherId { get; private init; }
    public Guid AccountId { get; private init; }
    public decimal DebitAmount { get; private init; }
    public decimal CreditAmount { get; private init; }
    public string Description { get; private init; } = "";
    public string ReferenceNumber { get; private init; } = "";
}

public sealed class LedgerEntry : ITenantRecord
{
    private LedgerEntry() { }

    internal LedgerEntry(Voucher voucher, VoucherEntry entry, Guid user, DateTime now)
    {
        OrganizationId = voucher.OrganizationId;
        AccountId = entry.AccountId;
        VoucherId = voucher.Id;
        VoucherEntryId = entry.Id;
        VoucherType = voucher.VoucherType;
        TransactionDate = voucher.VoucherDate;
        ReferenceNumber = entry.ReferenceNumber.Length == 0 ? voucher.ReferenceNumber : entry.ReferenceNumber;
        Description = entry.Description.Length == 0 ? voucher.Description : entry.Description;
        DebitAmount = entry.DebitAmount;
        CreditAmount = entry.CreditAmount;
        CurrencyCode = voucher.CurrencyCode;
        CreatedAt = now;
        CreatedBy = user;
    }

    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; }
    public Guid AccountId { get; private init; }
    public Guid VoucherId { get; private init; }
    public Guid VoucherEntryId { get; private init; }
    public VoucherType VoucherType { get; private init; }
    public DateOnly TransactionDate { get; private init; }
    public string ReferenceNumber { get; private init; } = "";
    public string Description { get; private init; } = "";
    public decimal DebitAmount { get; private init; }
    public decimal CreditAmount { get; private init; }
    public string CurrencyCode { get; private init; } = "";
    public DateTime CreatedAt { get; private init; }
    public Guid CreatedBy { get; private init; }
}
