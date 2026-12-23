using System.Runtime.Serialization;

namespace Accounting.SoapApi.Contracts;

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class TrialLine
{
    [DataMember(Order = 1)] public string AccountId { get; set; } = "";
    [DataMember(Order = 2)] public string AccountCode { get; set; } = "";
    [DataMember(Order = 3)] public string AccountName { get; set; } = "";
    [DataMember(Order = 4)] public string AccountType { get; set; } = "";
    [DataMember(Order = 5)] public decimal OpeningBalance { get; set; }
    [DataMember(Order = 6)] public decimal PeriodDebit { get; set; }
    [DataMember(Order = 7)] public decimal PeriodCredit { get; set; }
    [DataMember(Order = 8)] public decimal ClosingDebit { get; set; }
    [DataMember(Order = 9)] public decimal ClosingCredit { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class TrialView
{
    [DataMember(Order = 1)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 2)] public TrialLine[] Lines { get; set; } = [];
    [DataMember(Order = 3)] public decimal TotalDebit { get; set; }
    [DataMember(Order = 4)] public decimal TotalCredit { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class GeneralLedgerView
{
    [DataMember(Order = 1)] public PagedLedgerView? Entries { get; set; }
    [DataMember(Order = 2)] public BalanceView[] Balances { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class BalanceSheetView
{
    [DataMember(Order = 1)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 2)] public string AsOfDate { get; set; } = "";
    [DataMember(Order = 3)] public decimal Assets { get; set; }
    [DataMember(Order = 4)] public decimal Liabilities { get; set; }
    [DataMember(Order = 5)] public decimal Equity { get; set; }
    [DataMember(Order = 6)] public decimal CurrentAndPriorUnclosedEarnings { get; set; }
    [DataMember(Order = 7)] public decimal TotalLiabilitiesAndEquity { get; set; }
    [DataMember(Order = 8)] public TrialLine[] Lines { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class ProfitAndLossView
{
    [DataMember(Order = 1)] public string CurrencyCode { get; set; } = "";
    [DataMember(Order = 2)] public string From { get; set; } = "";
    [DataMember(Order = 3)] public string To { get; set; } = "";
    [DataMember(Order = 4)] public decimal Revenue { get; set; }
    [DataMember(Order = 5)] public decimal Expenses { get; set; }
    [DataMember(Order = 6)] public decimal NetIncome { get; set; }
    [DataMember(Order = 7)] public TrialLine[] Lines { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PageInput
{
    [DataMember(Order = 1)] public int Page { get; set; }
    [DataMember(Order = 2)] public int PageSize { get; set; }
    [DataMember(Order = 3)] public string? Search { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class OrganizationInput
{
    [DataMember(Order = 1)] public string Name { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class OrganizationChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Name { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class OrganizationView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string Name { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class SettingsInput
{
    [DataMember(Order = 1)] public string BaseCurrency { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class SettingsView
{
    [DataMember(Order = 1)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 2)] public string BaseCurrency { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class MappingInput
{
    [DataMember(Order = 1)] public string MappingType { get; set; } = "";
    [DataMember(Order = 2)] public string AccountId { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class MappingKey
{
    [DataMember(Order = 1)] public string MappingType { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class MappingView
{
    [DataMember(Order = 1)] public string MappingType { get; set; } = "";
    [DataMember(Order = 2)] public string AccountId { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PartyInput
{
    [DataMember(Order = 1)] public string Code { get; set; } = "";
    [DataMember(Order = 2)] public string Name { get; set; } = "";
    [DataMember(Order = 3)] public string? Email { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PartyChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public PartyInput? Party { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PartyView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string Code { get; set; } = "";
    [DataMember(Order = 4)] public string Name { get; set; } = "";
    [DataMember(Order = 5)] public string Email { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PeriodInput
{
    [DataMember(Order = 1)] public string Name { get; set; } = "";
    [DataMember(Order = 2)] public string StartDate { get; set; } = "";
    [DataMember(Order = 3)] public string EndDate { get; set; } = "";
    [DataMember(Order = 4)] public bool IsClosed { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PeriodChange
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public PeriodInput? Period { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PeriodView
{
    [DataMember(Order = 1)] public string Id { get; set; } = "";
    [DataMember(Order = 2)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 3)] public string Name { get; set; } = "";
    [DataMember(Order = 4)] public string StartDate { get; set; } = "";
    [DataMember(Order = 5)] public string EndDate { get; set; } = "";
    [DataMember(Order = 6)] public bool IsClosed { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class LoginInput
{
    [DataMember(Order = 1)] public string UsernameOrEmail { get; set; } = "";
    [DataMember(Order = 2)] public string Password { get; set; } = "";
    [DataMember(Order = 3)] public string OrganizationId { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class RefreshInput
{
    [DataMember(Order = 1)] public string RefreshToken { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class ChangePasswordInput
{
    [DataMember(Order = 1)] public string CurrentPassword { get; set; } = "";
    [DataMember(Order = 2)] public string NewPassword { get; set; } = "";
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class TokenView
{
    [DataMember(Order = 1)] public string AccessToken { get; set; } = "";
    [DataMember(Order = 2)] public string RefreshToken { get; set; } = "";
    [DataMember(Order = 3)] public string TokenType { get; set; } = "";
    [DataMember(Order = 4)] public DateTime ExpiresAt { get; set; }
    [DataMember(Order = 5)] public string UserId { get; set; } = "";
    [DataMember(Order = 6)] public string Username { get; set; } = "";
    [DataMember(Order = 7)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 8)] public string[] Roles { get; set; } = [];
    [DataMember(Order = 9)] public string[] Permissions { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class UserView
{
    [DataMember(Order = 1)] public string UserId { get; set; } = "";
    [DataMember(Order = 2)] public string Username { get; set; } = "";
    [DataMember(Order = 3)] public string Email { get; set; } = "";
    [DataMember(Order = 4)] public string OrganizationId { get; set; } = "";
    [DataMember(Order = 5)] public string[] Roles { get; set; } = [];
    [DataMember(Order = 6)] public string[] Permissions { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class UserInput
{
    [DataMember(Order = 1)] public string Username { get; set; } = "";
    [DataMember(Order = 2)] public string Email { get; set; } = "";
    [DataMember(Order = 3)] public string Password { get; set; } = "";
    [DataMember(Order = 4)] public string[] Roles { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class UserRolesInput
{
    [DataMember(Order = 1)] public string UserId { get; set; } = "";
    [DataMember(Order = 2)] public string[] Roles { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class Acknowledgement
{
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class EmptyInput
{}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedUserView
{
    [DataMember(Order = 1)] public UserView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedOrganizationView
{
    [DataMember(Order = 1)] public OrganizationView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedAccountView
{
    [DataMember(Order = 1)] public AccountView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedVoucherView
{
    [DataMember(Order = 1)] public VoucherView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedLedgerView
{
    [DataMember(Order = 1)] public LedgerView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedInvoiceView
{
    [DataMember(Order = 1)] public InvoiceView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedPaymentView
{
    [DataMember(Order = 1)] public PaymentView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedPartyView
{
    [DataMember(Order = 1)] public PartyView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedPeriodView
{
    [DataMember(Order = 1)] public PeriodView[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}

[DataContract(Namespace = XmlNamespaces.Data)]
public sealed class PagedStatementLine
{
    [DataMember(Order = 1)] public StatementLine[] Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public int TotalCount { get; set; }
}
