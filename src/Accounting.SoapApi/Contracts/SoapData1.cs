using System.Runtime.Serialization;

namespace Accounting.SoapApi.Contracts;

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AccountInput
{
    [DataMember(Order = 1)] public string AccountCode { get; set; } = "";
    [DataMember(Order = 2)] public string AccountName { get; set; } = "";
    [DataMember(Order = 3)] public string AccountType { get; set; } = "";
    [DataMember(Order = 4)] public string? ParentAccountId { get; set; }
    [DataMember(Order = 5)] public string? Description { get; set; }
    [DataMember(Order = 6)] public bool IsPostingAccount { get; set; }
    [DataMember(Order = 7)] public bool IsActive { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AccountView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string AccountCode { get; set; } = "";
    [DataMember(Order = 4)] public string AccountName { get; set; } = "";
    [DataMember(Order = 5)] public string AccountType { get; set; } = "";
    [DataMember(Order = 6)] public string? ParentAccountId { get; set; }
    [DataMember(Order = 7)] public string Description { get; set; } = "";
    [DataMember(Order = 8)] public bool IsPostingAccount { get; set; }
    [DataMember(Order = 9)] public bool IsActive { get; set; }
    [DataMember(Order = 10)] public DateTime CreatedAt { get; set; }
    [DataMember(Order = 11)] public string CreatedBy { get; set; } = "";
    [DataMember(Order = 12)] public DateTime? UpdatedAt { get; set; }
    [DataMember(Order = 13)] public string? UpdatedBy { get; set; }
    [DataMember(Order = 14)] public bool IsDeleted { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AccountFilter
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? Search { get; set; }
    [DataMember(Order = 4)] public string? SortBy { get; set; }
    [DataMember(Order = 5)] public bool Descending { get; set; }
    [DataMember(Order = 6)] public string? AccountType { get; set; }
    [DataMember(Order = 7)] public bool? IsActive { get; set; }
    [DataMember(Order = 8)] public string? ParentAccountId { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AccountChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public AccountInput? Account { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class EntityKey
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class VersionKey
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Version { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class DocumentAction
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Version { get; set; } = "";
    [DataMember(Order = 3)] public string IdempotencyKey { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class DocumentReversal
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Version { get; set; } = "";
    [DataMember(Order = 3)] public string Date { get; set; } = "";
    [DataMember(Order = 4)] public string IdempotencyKey { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class EntryData
{
    [DataMember(Order = 1)] public string AccountId { get; set; } = "";
    [DataMember(Order = 2)] public decimal DebitAmount { get; set; }
    [DataMember(Order = 3)] public decimal CreditAmount { get; set; }
    [DataMember(Order = 4)] public string? Description { get; set; }
    [DataMember(Order = 5)] public string? ReferenceNumber { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class EntryView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string AccountId { get; set; } = "";
    [DataMember(Order = 3)] public decimal DebitAmount { get; set; }
    [DataMember(Order = 4)] public decimal CreditAmount { get; set; }
    [DataMember(Order = 5)] public string Description { get; set; } = "";
    [DataMember(Order = 6)] public string ReferenceNumber { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class VoucherInput
{
    [DataMember(Order = 1)] public string VoucherType { get; set; } = "";
    [DataMember(Order = 2)] public string VoucherDate { get; set; } = "";
    [DataMember(Order = 3)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 4)] public string? ReferenceNumber { get; set; }
    [DataMember(Order = 5)] public string? Description { get; set; }
    [DataMember(Order = 6)] public EntryData[] Entries { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class VoucherChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Version { get; set; } = "";
    [DataMember(Order = 3)] public VoucherInput? Voucher { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class VoucherView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string VoucherNumber { get; set; } = "";
    [DataMember(Order = 4)] public string VoucherType { get; set; } = "";
    [DataMember(Order = 5)] public string VoucherDate { get; set; } = "";
    [DataMember(Order = 6)] public string ReferenceNumber { get; set; } = "";
    [DataMember(Order = 7)] public string Description { get; set; } = "";
    [DataMember(Order = 8)] public string Status { get; set; } = "";
    [DataMember(Order = 9)] public decimal TotalDebit { get; set; }
    [DataMember(Order = 10)] public decimal TotalCredit { get; set; }
    [DataMember(Order = 11)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 12)] public DateTime CreatedAt { get; set; }
    [DataMember(Order = 13)] public string CreatedBy { get; set; } = "";
    [DataMember(Order = 14)] public DateTime? UpdatedAt { get; set; }
    [DataMember(Order = 15)] public string? UpdatedBy { get; set; }
    [DataMember(Order = 16)] public DateTime? ApprovedAt { get; set; }
    [DataMember(Order = 17)] public string? ApprovedBy { get; set; }
    [DataMember(Order = 18)] public DateTime? PostedAt { get; set; }
    [DataMember(Order = 19)] public string? PostedBy { get; set; }
    [DataMember(Order = 20)] public string? ReversalOfVoucherId { get; set; }
    [DataMember(Order = 21)] public string ConcurrencyVersion { get; set; } = "";
    [DataMember(Order = 22)] public EntryView[] Entries { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class VoucherFilter
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? VoucherType { get; set; }
    [DataMember(Order = 4)] public string? Status { get; set; }
    [DataMember(Order = 5)] public string? From { get; set; }
    [DataMember(Order = 6)] public string? To { get; set; }
    [DataMember(Order = 7)] public string? ReferenceNumber { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class ItemData
{
    [DataMember(Order = 1)] public string ItemCode { get; set; } = "";
    [DataMember(Order = 2)] public string Description { get; set; } = "";
    [DataMember(Order = 3)] public decimal Quantity { get; set; }
    [DataMember(Order = 4)] public decimal UnitPrice { get; set; }
    [DataMember(Order = 5)] public decimal DiscountAmount { get; set; }
    [DataMember(Order = 6)] public decimal TaxRate { get; set; }
    [DataMember(Order = 7)] public string AccountId { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class ItemView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string ItemCode { get; set; } = "";
    [DataMember(Order = 3)] public string Description { get; set; } = "";
    [DataMember(Order = 4)] public decimal Quantity { get; set; }
    [DataMember(Order = 5)] public decimal UnitPrice { get; set; }
    [DataMember(Order = 6)] public decimal DiscountAmount { get; set; }
    [DataMember(Order = 7)] public decimal TaxRate { get; set; }
    [DataMember(Order = 8)] public decimal TaxAmount { get; set; }
    [DataMember(Order = 9)] public decimal LineTotal { get; set; }
    [DataMember(Order = 10)] public string AccountId { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class InvoiceInput
{
    [DataMember(Order = 1)] public string InvoiceType { get; set; } = "";
    [DataMember(Order = 2)] public string PartyId { get; set; } = "";
    [DataMember(Order = 3)] public string InvoiceDate { get; set; } = "";
    [DataMember(Order = 4)] public string DueDate { get; set; } = "";
    [DataMember(Order = 5)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 6)] public string? ReferenceNumber { get; set; }
    [DataMember(Order = 7)] public string? Notes { get; set; }
    [DataMember(Order = 8)] public ItemData[] Items { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class InvoiceChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Version { get; set; } = "";
    [DataMember(Order = 3)] public InvoiceInput? Invoice { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class InvoiceView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string InvoiceNumber { get; set; } = "";
    [DataMember(Order = 4)] public string InvoiceType { get; set; } = "";
    [DataMember(Order = 5)] public string? CustomerId { get; set; }
    [DataMember(Order = 6)] public string? SupplierId { get; set; }
    [DataMember(Order = 7)] public string InvoiceDate { get; set; } = "";
    [DataMember(Order = 8)] public string DueDate { get; set; } = "";
    [DataMember(Order = 9)] public string ReferenceNumber { get; set; } = "";
    [DataMember(Order = 10)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 11)] public decimal SubTotal { get; set; }
    [DataMember(Order = 12)] public decimal DiscountAmount { get; set; }
    [DataMember(Order = 13)] public decimal TaxAmount { get; set; }
    [DataMember(Order = 14)] public decimal TotalAmount { get; set; }
    [DataMember(Order = 15)] public decimal PaidAmount { get; set; }
    [DataMember(Order = 16)] public decimal OutstandingAmount { get; set; }
    [DataMember(Order = 17)] public string Status { get; set; } = "";
    [DataMember(Order = 18)] public string? LinkedVoucherId { get; set; }
    [DataMember(Order = 19)] public string? CancellationVoucherId { get; set; }
    [DataMember(Order = 20)] public string Notes { get; set; } = "";
    [DataMember(Order = 21)] public DateTime CreatedAt { get; set; }
    [DataMember(Order = 22)] public string CreatedBy { get; set; } = "";
    [DataMember(Order = 23)] public DateTime? UpdatedAt { get; set; }
    [DataMember(Order = 24)] public string? UpdatedBy { get; set; }
    [DataMember(Order = 25)] public string ConcurrencyVersion { get; set; } = "";
    [DataMember(Order = 26)] public ItemView[] Items { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class InvoiceFilter
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? InvoiceType { get; set; }
    [DataMember(Order = 4)] public string? Status { get; set; }
    [DataMember(Order = 5)] public string? PartyId { get; set; }
    [DataMember(Order = 6)] public string? From { get; set; }
    [DataMember(Order = 7)] public string? To { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PaymentInput
{
    [DataMember(Order = 1)] public string InvoiceId { get; set; } = "";
    [DataMember(Order = 2)] public string PaymentDate { get; set; } = "";
    [DataMember(Order = 3)] public decimal Amount { get; set; }
    [DataMember(Order = 4)] public string PaymentMethod { get; set; } = "";
    [DataMember(Order = 5)] public string ReferenceNumber { get; set; } = "";
    [DataMember(Order = 6)] public string BankOrCashAccountId { get; set; } = "";
    [DataMember(Order = 7)] public string IdempotencyKey { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PaymentReversal
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Date { get; set; } = "";
    [DataMember(Order = 3)] public string IdempotencyKey { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PaymentView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string PaymentNumber { get; set; } = "";
    [DataMember(Order = 4)] public string InvoiceId { get; set; } = "";
    [DataMember(Order = 5)] public string PaymentDate { get; set; } = "";
    [DataMember(Order = 6)] public decimal Amount { get; set; }
    [DataMember(Order = 7)] public string PaymentMethod { get; set; } = "";
    [DataMember(Order = 8)] public string ReferenceNumber { get; set; } = "";
    [DataMember(Order = 9)] public string BankOrCashAccountId { get; set; } = "";
    [DataMember(Order = 10)] public string VoucherId { get; set; } = "";
    [DataMember(Order = 11)] public string Status { get; set; } = "";
    [DataMember(Order = 12)] public string? ReversalVoucherId { get; set; }
    [DataMember(Order = 13)] public string? ReversedOn { get; set; }
    [DataMember(Order = 14)] public DateTime CreatedAt { get; set; }
    [DataMember(Order = 15)] public string CreatedBy { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PaymentFilter
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? InvoiceId { get; set; }
    [DataMember(Order = 4)] public string? From { get; set; }
    [DataMember(Order = 5)] public string? To { get; set; }
    [DataMember(Order = 6)] public string? Status { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class LedgerFilter
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? AccountId { get; set; }
    [DataMember(Order = 4)] public string? From { get; set; }
    [DataMember(Order = 5)] public string? To { get; set; }
    [DataMember(Order = 6)] public string? VoucherType { get; set; }
    [DataMember(Order = 7)] public string? ReferenceNumber { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class LedgerView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string AccountId { get; set; } = "";
    [DataMember(Order = 4)] public string VoucherId { get; set; } = "";
    [DataMember(Order = 5)] public string VoucherEntryId { get; set; } = "";
    [DataMember(Order = 6)] public string VoucherType { get; set; } = "";
    [DataMember(Order = 7)] public string TransactionDate { get; set; } = "";
    [DataMember(Order = 8)] public string ReferenceNumber { get; set; } = "";
    [DataMember(Order = 9)] public string Description { get; set; } = "";
    [DataMember(Order = 10)] public decimal DebitAmount { get; set; }
    [DataMember(Order = 11)] public decimal CreditAmount { get; set; }
    [DataMember(Order = 12)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 13)] public DateTime CreatedAt { get; set; }
    [DataMember(Order = 14)] public string CreatedBy { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class BalanceInput
{
    [DataMember(Order = 1)] public string AccountId { get; set; } = "";
    [DataMember(Order = 2)] public string From { get; set; } = "";
    [DataMember(Order = 3)] public string To { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class BalanceView
{
    [DataMember(Order = 1)] public string AccountId { get; set; } = "";
    [DataMember(Order = 2)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 3)] public decimal OpeningBalance { get; set; }
    [DataMember(Order = 4)] public decimal PeriodDebit { get; set; }
    [DataMember(Order = 5)] public decimal PeriodCredit { get; set; }
    [DataMember(Order = 6)] public decimal ClosingBalance { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class DateRange
{
    [DataMember(Order = 1)] public string From { get; set; } = "";
    [DataMember(Order = 2)] public string To { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AsOf
{
    [DataMember(Order = 1)] public string Date { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class StatementFilter
{
    [DataMember(Order = 1)] public string PartyId { get; set; } = "";
    [DataMember(Order = 2)] public string From { get; set; } = "";
    [DataMember(Order = 3)] public string To { get; set; } = "";
    [DataMember(Order = 4)] public int Page { get; set; }
    [DataMember(Order = 5)] public int PageSize { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class StatementLine
{
    [DataMember(Order = 1)] public string Date { get; set; } = "";
    [DataMember(Order = 2)] public string InvoiceId { get; set; } = "";
    [DataMember(Order = 3)] public string VoucherId { get; set; } = "";
    [DataMember(Order = 4)] public string DocumentNumber { get; set; } = "";
    [DataMember(Order = 5)] public string EventType { get; set; } = "";
    [DataMember(Order = 6)] public decimal Movement { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class StatementView
{
    [DataMember(Order = 1)] public string PartyId { get; set; } = "";
    [DataMember(Order = 2)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 3)] public decimal OpeningBalance { get; set; }
    [DataMember(Order = 4)] public decimal ClosingBalance { get; set; }
    [DataMember(Order = 5)] public PagedStatementLine? Lines { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AgingLine
{
    [DataMember(Order = 1)] public string InvoiceId { get; set; } = "";
    [DataMember(Order = 2)] public string PartyId { get; set; } = "";
    [DataMember(Order = 3)] public string InvoiceNumber { get; set; } = "";
    [DataMember(Order = 4)] public string DueDate { get; set; } = "";
    [DataMember(Order = 5)] public decimal Current { get; set; }
    [DataMember(Order = 6)] public decimal Days1To30 { get; set; }
    [DataMember(Order = 7)] public decimal Days31To60 { get; set; }
    [DataMember(Order = 8)] public decimal Days61To90 { get; set; }
    [DataMember(Order = 9)] public decimal DaysOver90 { get; set; }
    [DataMember(Order = 10)] public decimal Outstanding { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class AgingView
{
    [DataMember(Order = 1)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 2)] public AgingLine[] Lines { get; set; } = [];
    [DataMember(Order = 3)] public decimal TotalOutstanding { get; set; }
}
