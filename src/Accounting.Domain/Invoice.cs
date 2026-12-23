namespace Accounting.Domain;

public record ItemInput(string ItemCode, string Description, decimal Quantity, decimal UnitPrice,
    decimal DiscountAmount, decimal TaxRate, Guid AccountId);

public sealed class Invoice : AuditedRecord
{
    private readonly List<InvoiceItem> _items = [];
    private Invoice() { }

    public Invoice(Guid org, string number, InvoiceType type, Guid partyId, DateOnly date, DateOnly due,
        string currency, string? reference, string? notes, IEnumerable<ItemInput> items, Guid user, DateTime now)
    {
        OrganizationId = org;
        InvoiceNumber = number;
        InvoiceType = Rules.Defined(type);
        CurrencyCode = currency;
        CreatedAt = now;
        CreatedBy = user;
        Replace(partyId, date, due, reference, notes, items, user, now);
        UpdatedAt = null;
        UpdatedBy = null;
    }

    public string InvoiceNumber { get; private init; } = "";
    public InvoiceType InvoiceType { get; private init; }
    public Guid? CustomerId { get; private set; }
    public Guid? SupplierId { get; private set; }
    public DateOnly InvoiceDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string ReferenceNumber { get; private set; } = "";
    public string CurrencyCode { get; private init; } = "";
    public decimal SubTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal OutstandingAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public Guid? LinkedVoucherId { get; private set; }
    public Guid? SettlementAccountId { get; private set; }
    public Guid? CancellationVoucherId { get; private set; }
    public DateOnly? CancelledOn { get; private set; }
    public string Notes { get; private set; } = "";
    public Guid ConcurrencyVersion { get; private set; }
    public IReadOnlyCollection<InvoiceItem> Items => _items.AsReadOnly();

    public void EnsureDraft() => Rules.Require(Status == InvoiceStatus.Draft, "INVALID_INVOICE_STATUS",
        "Only draft invoices can be changed.");

    public void Replace(Guid partyId, DateOnly date, DateOnly due, string? reference, string? notes,
        IEnumerable<ItemInput> items, Guid user, DateTime now)
    {
        EnsureDraft();
        Rules.Require(partyId != Guid.Empty && date != default && due >= date, "VALIDATION_ERROR",
            "An invoice requires a counterparty and a due date on or after the invoice date.");
        var lines = items.Select(item => new InvoiceItem(OrganizationId, Id, item)).ToList();
        Rules.Require(lines.Count is >= 1 and <= 200, "VALIDATION_ERROR", "Supply between 1 and 200 invoice items.");
        SubTotal = Rules.Amount(lines.Sum(item => item.GrossAmount));
        DiscountAmount = Rules.Amount(lines.Sum(item => item.DiscountAmount));
        TaxAmount = Rules.Amount(lines.Sum(item => item.TaxAmount));
        TotalAmount = Rules.Amount(lines.Sum(item => item.LineTotal));
        Rules.Require(TotalAmount > 0, "VALIDATION_ERROR", "The invoice total must be positive.");
        OutstandingAmount = TotalAmount;
        CustomerId = InvoiceType == InvoiceType.Sales ? partyId : null;
        SupplierId = InvoiceType == InvoiceType.Purchase ? partyId : null;
        InvoiceDate = date;
        DueDate = due;
        ReferenceNumber = Rules.Text(reference, 100);
        Notes = Rules.Text(notes, 1000);
        _items.Clear();
        _items.AddRange(lines);
        Changed(user, now);
    }

    public void Approve(Guid user, DateTime now)
    {
        EnsureDraft();
        Rules.DifferentApprover(CreatedBy, user);
        Status = InvoiceStatus.Approved;
        Changed(user, now);
    }

    public void Issue(Guid voucherId, Guid settlementAccountId, Guid user, DateTime now)
    {
        Rules.Require(Status == InvoiceStatus.Approved, "INVALID_INVOICE_STATUS", "Issuing requires an approved invoice.");
        LinkedVoucherId = voucherId;
        SettlementAccountId = settlementAccountId;
        Status = InvoiceStatus.Issued;
        Changed(user, now);
    }

    public void Cancel(Guid? voucherId, DateOnly? date, Guid user, DateTime now)
    {
        Rules.Require(Status is InvoiceStatus.Draft or InvoiceStatus.Approved or InvoiceStatus.Issued && PaidAmount == 0,
            "INVALID_INVOICE_STATUS", "Reverse all payments before cancelling an issued invoice.");
        Rules.Require((LinkedVoucherId is null && voucherId is null && date is null)
            || (LinkedVoucherId is not null && voucherId is not null && date >= InvoiceDate),
            "VALIDATION_ERROR", "An issued invoice requires a dated reversal voucher.");
        CancellationVoucherId = voucherId;
        CancelledOn = date;
        OutstandingAmount = 0;
        Status = InvoiceStatus.Cancelled;
        Changed(user, now);
    }

    public void ApplyPayment(decimal amount, Guid user, DateTime now)
    {
        Rules.Require(Status is InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid or InvoiceStatus.Paid,
            "INVALID_INVOICE_STATUS", "Payments require an issued invoice.");
        Rules.Require(amount > 0, "VALIDATION_ERROR", "The payment amount must be positive.");
        Rules.Require(amount <= OutstandingAmount, "PAYMENT_EXCEEDS_OUTSTANDING_AMOUNT",
            "The payment exceeds the outstanding amount.");
        SetPaid(PaidAmount + amount, user, now);
    }

    public void ReversePayment(decimal amount, Guid user, DateTime now)
    {
        Rules.Require(Status is InvoiceStatus.PartiallyPaid or InvoiceStatus.Paid && amount > 0 && amount <= PaidAmount,
            "INVALID_INVOICE_STATUS", "The invoice does not have enough applied payments to reverse this amount.");
        SetPaid(PaidAmount - amount, user, now);
    }

    private void SetPaid(decimal paid, Guid user, DateTime now)
    {
        PaidAmount = paid;
        OutstandingAmount = TotalAmount - paid;
        Status = OutstandingAmount == 0 ? InvoiceStatus.Paid : paid == 0 ? InvoiceStatus.Issued : InvoiceStatus.PartiallyPaid;
        Changed(user, now);
    }

    private void Changed(Guid user, DateTime now)
    {
        ConcurrencyVersion = Guid.NewGuid();
        Touch(user, now);
    }
}

public sealed class InvoiceItem : ITenantRecord
{
    private InvoiceItem() { }

    internal InvoiceItem(Guid org, Guid invoiceId, ItemInput input)
    {
        OrganizationId = org;
        InvoiceId = invoiceId;
        AccountId = input.AccountId;
        ItemCode = Rules.Text(input.ItemCode, 64, true);
        Description = Rules.Text(input.Description, 1000, true);
        Quantity = Rules.Amount(input.Quantity);
        UnitPrice = Rules.Amount(input.UnitPrice);
        DiscountAmount = Rules.Amount(input.DiscountAmount);
        TaxRate = Rules.Amount(input.TaxRate);
        Rules.Require(Quantity > 0 && TaxRate <= 100 && AccountId != Guid.Empty, "VALIDATION_ERROR",
            "Quantity must be positive, tax must be between 0 and 100 percent and an account is required.");
        GrossAmount = Rules.Round(Quantity * UnitPrice);
        Rules.Require(DiscountAmount <= GrossAmount, "VALIDATION_ERROR", "The discount cannot exceed the line subtotal.");
        TaxAmount = Rules.Round((GrossAmount - DiscountAmount) * TaxRate / 100);
        LineTotal = Rules.Amount(GrossAmount - DiscountAmount + TaxAmount);
    }

    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; }
    public Guid InvoiceId { get; private init; }
    public string ItemCode { get; private init; } = "";
    public string Description { get; private init; } = "";
    public decimal Quantity { get; private init; }
    public decimal UnitPrice { get; private init; }
    public decimal GrossAmount { get; private init; }
    public decimal DiscountAmount { get; private init; }
    public decimal TaxRate { get; private init; }
    public decimal TaxAmount { get; private init; }
    public decimal LineTotal { get; private init; }
    public Guid AccountId { get; private init; }
}

public sealed class Payment : ITenantRecord
{
    private Payment() { }

    public Payment(Guid org, string number, Guid invoiceId, DateOnly date, decimal amount, PaymentMethod method,
        string reference, Guid cashAccountId, Guid voucherId, Guid user, DateTime now)
    {
        OrganizationId = org;
        PaymentNumber = number;
        InvoiceId = invoiceId;
        PaymentDate = date;
        Amount = Rules.Amount(amount);
        Rules.Require(Amount > 0, "VALIDATION_ERROR", "The payment amount must be positive.");
        PaymentMethod = Rules.Defined(method);
        ReferenceNumber = Rules.Text(reference, 100, true);
        BankOrCashAccountId = cashAccountId;
        VoucherId = voucherId;
        CreatedBy = user;
        CreatedAt = now;
    }

    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; }
    public string PaymentNumber { get; private init; } = "";
    public Guid InvoiceId { get; private init; }
    public DateOnly PaymentDate { get; private init; }
    public decimal Amount { get; private init; }
    public PaymentMethod PaymentMethod { get; private init; }
    public string ReferenceNumber { get; private init; } = "";
    public Guid BankOrCashAccountId { get; private init; }
    public Guid VoucherId { get; private init; }
    public PaymentStatus Status { get; private set; }
    public Guid? ReversalVoucherId { get; private set; }
    public DateOnly? ReversedOn { get; private set; }
    public DateTime CreatedAt { get; private init; }
    public Guid CreatedBy { get; private init; }

    public void Reverse(Guid reversalVoucherId, DateOnly date)
    {
        Rules.Require(Status == PaymentStatus.Posted, "DUPLICATE_TRANSACTION", "The payment was already reversed.");
        Rules.Require(date >= PaymentDate, "VALIDATION_ERROR", "A reversal cannot predate the payment.");
        ReversalVoucherId = reversalVoucherId;
        ReversedOn = date;
        Status = PaymentStatus.Reversed;
    }
}
