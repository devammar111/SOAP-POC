// Generated from captured WSDLs, application DTOs and backend permission registry.

export type AccountType = "Asset" | "Liability" | "Equity" | "Revenue" | "Expense";
export type VoucherType = "Journal" | "Payment" | "Receipt" | "Contra" | "Sales" | "Purchase";
export type VoucherStatus = "Draft" | "PendingApproval" | "Approved" | "Posted" | "Rejected" | "Reversed" | "Cancelled";
export type InvoiceType = "Sales" | "Purchase";
export type InvoiceStatus = "Draft" | "Approved" | "Issued" | "PartiallyPaid" | "Paid" | "Cancelled";
export type PaymentMethod = "Cash" | "BankTransfer" | "Cheque" | "Card";
export type PaymentStatus = "Posted" | "Reversed";
export type MappingType = "Receivables" | "Payables" | "OutputTax" | "InputTax" | "Cash" | "Bank";
export interface AccountInput {
  AccountCode: string;
  AccountName: string;
  AccountType: AccountType;
  ParentAccountId: string | null;
  Description: string | null;
  IsPostingAccount: boolean;
  IsActive: boolean;
}
export interface AccountView {
  Id: string;
  OrganizationId: string;
  AccountCode: string;
  AccountName: string;
  AccountType: AccountType;
  ParentAccountId: string | null;
  Description: string;
  IsPostingAccount: boolean;
  IsActive: boolean;
  CreatedAt: string;
  CreatedBy: string;
  UpdatedAt: string | null;
  UpdatedBy: string | null;
  IsDeleted: boolean;
}
export interface AccountFilter {
  Page: number;
  PageSize: number;
  Search: string | null;
  SortBy: string | null;
  Descending: boolean;
  AccountType: AccountType | null;
  IsActive: boolean | null;
  ParentAccountId: string | null;
}
export interface AccountChange {
  Id: string;
  Account: AccountInput;
}
export interface EntityKey {
  Id: string;
}
export interface VersionKey {
  Id: string;
  Version: string;
}
export interface DocumentAction {
  Id: string;
  Version: string;
  IdempotencyKey: string;
}
export interface DocumentReversal {
  Id: string;
  Version: string;
  Date: string;
  IdempotencyKey: string;
}
export interface EntryData {
  AccountId: string;
  DebitAmount: string;
  CreditAmount: string;
  Description: string | null;
  ReferenceNumber: string | null;
}
export interface EntryView {
  Id: string;
  AccountId: string;
  DebitAmount: string;
  CreditAmount: string;
  Description: string;
  ReferenceNumber: string;
}
export interface VoucherInput {
  VoucherType: VoucherType;
  VoucherDate: string;
  CurrencyCode: string;
  ReferenceNumber: string | null;
  Description: string | null;
  Entries: EntryData[];
}
export interface VoucherChange {
  Id: string;
  Version: string;
  Voucher: VoucherInput;
}
export interface VoucherView {
  Id: string;
  OrganizationId: string;
  VoucherNumber: string;
  VoucherType: VoucherType;
  VoucherDate: string;
  ReferenceNumber: string;
  Description: string;
  Status: VoucherStatus;
  TotalDebit: string;
  TotalCredit: string;
  CurrencyCode: string;
  CreatedAt: string;
  CreatedBy: string;
  UpdatedAt: string | null;
  UpdatedBy: string | null;
  ApprovedAt: string | null;
  ApprovedBy: string | null;
  PostedAt: string | null;
  PostedBy: string | null;
  ReversalOfVoucherId: string | null;
  ConcurrencyVersion: string;
  Entries: EntryView[];
}
export interface VoucherFilter {
  Page: number;
  PageSize: number;
  VoucherType: VoucherType | null;
  Status: VoucherStatus | null;
  From: string | null;
  To: string | null;
  ReferenceNumber: string | null;
}
export interface ItemData {
  ItemCode: string;
  Description: string;
  Quantity: string;
  UnitPrice: string;
  DiscountAmount: string;
  TaxRate: string;
  AccountId: string;
}
export interface ItemView {
  Id: string;
  ItemCode: string;
  Description: string;
  Quantity: string;
  UnitPrice: string;
  DiscountAmount: string;
  TaxRate: string;
  TaxAmount: string;
  LineTotal: string;
  AccountId: string;
}
export interface InvoiceInput {
  InvoiceType: InvoiceType;
  PartyId: string;
  InvoiceDate: string;
  DueDate: string;
  CurrencyCode: string;
  ReferenceNumber: string | null;
  Notes: string | null;
  Items: ItemData[];
}
export interface InvoiceChange {
  Id: string;
  Version: string;
  Invoice: InvoiceInput;
}
export interface InvoiceView {
  Id: string;
  OrganizationId: string;
  InvoiceNumber: string;
  InvoiceType: InvoiceType;
  CustomerId: string | null;
  SupplierId: string | null;
  InvoiceDate: string;
  DueDate: string;
  ReferenceNumber: string;
  CurrencyCode: string;
  SubTotal: string;
  DiscountAmount: string;
  TaxAmount: string;
  TotalAmount: string;
  PaidAmount: string;
  OutstandingAmount: string;
  Status: InvoiceStatus;
  LinkedVoucherId: string | null;
  CancellationVoucherId: string | null;
  Notes: string;
  CreatedAt: string;
  CreatedBy: string;
  UpdatedAt: string | null;
  UpdatedBy: string | null;
  ConcurrencyVersion: string;
  Items: ItemView[];
}
export interface InvoiceFilter {
  Page: number;
  PageSize: number;
  InvoiceType: InvoiceType | null;
  Status: InvoiceStatus | null;
  PartyId: string | null;
  From: string | null;
  To: string | null;
}
export interface PaymentInput {
  InvoiceId: string;
  PaymentDate: string;
  Amount: string;
  PaymentMethod: PaymentMethod;
  ReferenceNumber: string;
  BankOrCashAccountId: string;
  IdempotencyKey: string;
}
export interface PaymentReversal {
  Id: string;
  Date: string;
  IdempotencyKey: string;
}
export interface PaymentView {
  Id: string;
  OrganizationId: string;
  PaymentNumber: string;
  InvoiceId: string;
  PaymentDate: string;
  Amount: string;
  PaymentMethod: PaymentMethod;
  ReferenceNumber: string;
  BankOrCashAccountId: string;
  VoucherId: string;
  Status: PaymentStatus;
  ReversalVoucherId: string | null;
  ReversedOn: string | null;
  CreatedAt: string;
  CreatedBy: string;
}
export interface PaymentFilter {
  Page: number;
  PageSize: number;
  InvoiceId: string | null;
  From: string | null;
  To: string | null;
  Status: PaymentStatus | null;
}
export interface LedgerFilter {
  Page: number;
  PageSize: number;
  AccountId: string | null;
  From: string | null;
  To: string | null;
  VoucherType: VoucherType | null;
  ReferenceNumber: string | null;
}
export interface LedgerView {
  Id: string;
  OrganizationId: string;
  AccountId: string;
  VoucherId: string;
  VoucherEntryId: string;
  VoucherType: VoucherType;
  TransactionDate: string;
  ReferenceNumber: string;
  Description: string;
  DebitAmount: string;
  CreditAmount: string;
  CurrencyCode: string;
  CreatedAt: string;
  CreatedBy: string;
}
export interface BalanceInput {
  AccountId: string;
  From: string;
  To: string;
}
export interface BalanceView {
  AccountId: string;
  CurrencyCode: string;
  OpeningBalance: string;
  PeriodDebit: string;
  PeriodCredit: string;
  ClosingBalance: string;
}
export interface DateRange {
  From: string;
  To: string;
}
export interface AsOf {
  Date: string;
}
export interface StatementFilter {
  PartyId: string;
  From: string;
  To: string;
  Page: number;
  PageSize: number;
}
export interface StatementLine {
  Date: string;
  InvoiceId: string;
  VoucherId: string;
  DocumentNumber: string;
  EventType: string;
  Movement: string;
}
export interface StatementView {
  PartyId: string;
  CurrencyCode: string;
  OpeningBalance: string;
  ClosingBalance: string;
  Lines: PagedStatementLine;
}
export interface AgingLine {
  InvoiceId: string;
  PartyId: string;
  InvoiceNumber: string;
  DueDate: string;
  Current: string;
  Days1To30: string;
  Days31To60: string;
  Days61To90: string;
  DaysOver90: string;
  Outstanding: string;
}
export interface AgingView {
  CurrencyCode: string;
  Lines: AgingLine[];
  TotalOutstanding: string;
}
export interface TrialLine {
  AccountId: string;
  AccountCode: string;
  AccountName: string;
  AccountType: AccountType;
  OpeningBalance: string;
  PeriodDebit: string;
  PeriodCredit: string;
  ClosingDebit: string;
  ClosingCredit: string;
}
export interface TrialView {
  CurrencyCode: string;
  Lines: TrialLine[];
  TotalDebit: string;
  TotalCredit: string;
}
export interface GeneralLedgerView {
  Entries: PagedLedgerView;
  Balances: BalanceView[];
}
export interface BalanceSheetView {
  CurrencyCode: string;
  AsOfDate: string;
  Assets: string;
  Liabilities: string;
  Equity: string;
  CurrentAndPriorUnclosedEarnings: string;
  TotalLiabilitiesAndEquity: string;
  Lines: TrialLine[];
}
export interface ProfitAndLossView {
  CurrencyCode: string;
  From: string;
  To: string;
  Revenue: string;
  Expenses: string;
  NetIncome: string;
  Lines: TrialLine[];
}
export interface PageInput {
  Page: number;
  PageSize: number;
  Search: string | null;
}
export interface OrganizationInput {
  Name: string;
}
export interface OrganizationChange {
  Id: string;
  Name: string;
}
export interface OrganizationView {
  Id: string;
  Name: string;
}
export interface SettingsInput {
  BaseCurrency: string;
}
export interface SettingsView {
  OrganizationId: string;
  BaseCurrency: string;
}
export interface MappingInput {
  MappingType: MappingType;
  AccountId: string;
}
export interface MappingKey {
  MappingType: MappingType;
}
export interface MappingView {
  MappingType: MappingType;
  AccountId: string;
}
export interface PartyInput {
  Code: string;
  Name: string;
  Email: string | null;
}
export interface PartyChange {
  Id: string;
  Party: PartyInput;
}
export interface PartyView {
  Id: string;
  OrganizationId: string;
  Code: string;
  Name: string;
  Email: string;
}
export interface PeriodInput {
  Name: string;
  StartDate: string;
  EndDate: string;
  IsClosed: boolean;
}
export interface PeriodChange {
  Id: string;
  Period: PeriodInput;
}
export interface PeriodView {
  Id: string;
  OrganizationId: string;
  Name: string;
  StartDate: string;
  EndDate: string;
  IsClosed: boolean;
}
export interface LoginInput {
  UsernameOrEmail: string;
  Password: string;
  OrganizationId: string;
}
export interface RefreshInput {
  RefreshToken: string;
}
export interface ChangePasswordInput {
  CurrentPassword: string;
  NewPassword: string;
}
export interface TokenView {
  AccessToken: string;
  RefreshToken: string;
  TokenType: string;
  ExpiresAt: string;
  UserId: string;
  Username: string;
  OrganizationId: string;
  Roles: string[];
  Permissions: string[];
}
export interface UserView {
  UserId: string;
  Username: string;
  Email: string;
  OrganizationId: string;
  Roles: string[];
  Permissions: string[];
}
export interface UserInput {
  Username: string;
  Email: string;
  Password: string;
  Roles: string[];
}
export interface UserRolesInput {
  UserId: string;
  Roles: string[];
}
export interface Acknowledgement {
  Succeeded: boolean;
}
export type EmptyInput = Record<string, never>;
export interface PagedUserView {
  Items: UserView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedOrganizationView {
  Items: OrganizationView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedAccountView {
  Items: AccountView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedVoucherView {
  Items: VoucherView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedLedgerView {
  Items: LedgerView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedInvoiceView {
  Items: InvoiceView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedPaymentView {
  Items: PaymentView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedPartyView {
  Items: PartyView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedPeriodView {
  Items: PeriodView[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface PagedStatementLine {
  Items: StatementLine[];
  Page: number;
  PageSize: number;
  TotalCount: number;
}
export interface Operations {
  CreateAccount: { input: AccountInput; output: AccountView };
  GetAccountById: { input: EntityKey; output: AccountView };
  GetAccounts: { input: AccountFilter; output: PagedAccountView };
  UpdateAccount: { input: AccountChange; output: AccountView };
  DeleteAccount: { input: EntityKey; output: Acknowledgement };
  CreateAccountingPeriod: { input: PeriodInput; output: PeriodView };
  GetAccountingPeriodById: { input: EntityKey; output: PeriodView };
  GetAccountingPeriods: { input: PageInput; output: PagedPeriodView };
  UpdateAccountingPeriod: { input: PeriodChange; output: PeriodView };
  DeleteAccountingPeriod: { input: EntityKey; output: Acknowledgement };
  Login: { input: LoginInput; output: TokenView };
  RefreshToken: { input: RefreshInput; output: TokenView };
  RevokeToken: { input: RefreshInput; output: Acknowledgement };
  ChangePassword: { input: ChangePasswordInput; output: Acknowledgement };
  GetCurrentUser: { input: EmptyInput; output: UserView };
  CreateCustomer: { input: PartyInput; output: PartyView };
  GetCustomerById: { input: EntityKey; output: PartyView };
  GetCustomers: { input: PageInput; output: PagedPartyView };
  UpdateCustomer: { input: PartyChange; output: PartyView };
  DeleteCustomer: { input: EntityKey; output: Acknowledgement };
  CreateInvoice: { input: InvoiceInput; output: InvoiceView };
  GetInvoiceById: { input: EntityKey; output: InvoiceView };
  GetInvoices: { input: InvoiceFilter; output: PagedInvoiceView };
  UpdateInvoice: { input: InvoiceChange; output: InvoiceView };
  DeleteInvoice: { input: VersionKey; output: Acknowledgement };
  ApproveInvoice: { input: VersionKey; output: InvoiceView };
  IssueInvoice: { input: DocumentAction; output: InvoiceView };
  CancelInvoice: { input: DocumentReversal; output: InvoiceView };
  GetOutstandingInvoices: { input: InvoiceFilter; output: PagedInvoiceView };
  GetInvoicesByCustomer: { input: InvoiceFilter; output: PagedInvoiceView };
  GetInvoicesBySupplier: { input: InvoiceFilter; output: PagedInvoiceView };
  GetLedgerByAccount: { input: LedgerFilter; output: PagedLedgerView };
  GetLedgerEntries: { input: LedgerFilter; output: PagedLedgerView };
  GetAccountBalance: { input: BalanceInput; output: BalanceView };
  GetOpeningBalance: { input: BalanceInput; output: BalanceView };
  GetClosingBalance: { input: BalanceInput; output: BalanceView };
  GetTrialBalance: { input: DateRange; output: TrialView };
  GetGeneralLedgerReport: { input: LedgerFilter; output: GeneralLedgerView };
  CreateOrganization: { input: OrganizationInput; output: OrganizationView };
  GetOrganizationById: { input: EntityKey; output: OrganizationView };
  GetOrganizations: { input: PageInput; output: PagedOrganizationView };
  UpdateOrganization: { input: OrganizationChange; output: OrganizationView };
  DeleteOrganization: { input: EntityKey; output: Acknowledgement };
  CreateAccountingSettings: { input: SettingsInput; output: SettingsView };
  GetAccountingSettings: { input: EmptyInput; output: SettingsView };
  UpdateAccountingSettings: { input: SettingsInput; output: SettingsView };
  DeleteAccountingSettings: { input: EmptyInput; output: Acknowledgement };
  CreateAccountMapping: { input: MappingInput; output: MappingView };
  GetAccountMapping: { input: MappingKey; output: MappingView };
  GetAccountMappings: { input: EmptyInput; output: MappingView[] };
  UpdateAccountMapping: { input: MappingInput; output: MappingView };
  DeleteAccountMapping: { input: MappingKey; output: Acknowledgement };
  RecordPayment: { input: PaymentInput; output: PaymentView };
  GetPaymentById: { input: EntityKey; output: PaymentView };
  GetPayments: { input: PaymentFilter; output: PagedPaymentView };
  GetPaymentsByInvoice: { input: PaymentFilter; output: PagedPaymentView };
  ReversePayment: { input: PaymentReversal; output: PaymentView };
  GetBalanceSheet: { input: AsOf; output: BalanceSheetView };
  GetProfitAndLoss: { input: DateRange; output: ProfitAndLossView };
  GetAccountsReceivableAging: { input: AsOf; output: AgingView };
  GetAccountsPayableAging: { input: AsOf; output: AgingView };
  GetCustomerStatement: { input: StatementFilter; output: StatementView };
  GetSupplierStatement: { input: StatementFilter; output: StatementView };
  GetReportTrialBalance: { input: DateRange; output: TrialView };
  GetReportGeneralLedger: { input: LedgerFilter; output: GeneralLedgerView };
  CreateSupplier: { input: PartyInput; output: PartyView };
  GetSupplierById: { input: EntityKey; output: PartyView };
  GetSuppliers: { input: PageInput; output: PagedPartyView };
  UpdateSupplier: { input: PartyChange; output: PartyView };
  DeleteSupplier: { input: EntityKey; output: Acknowledgement };
  CreateUser: { input: UserInput; output: UserView };
  GetUserById: { input: EntityKey; output: UserView };
  GetUsers: { input: PageInput; output: PagedUserView };
  SetUserRoles: { input: UserRolesInput; output: UserView };
  RemoveUser: { input: EntityKey; output: Acknowledgement };
  CreateVoucher: { input: VoucherInput; output: VoucherView };
  GetVoucherById: { input: EntityKey; output: VoucherView };
  GetVouchers: { input: VoucherFilter; output: PagedVoucherView };
  UpdateVoucher: { input: VoucherChange; output: VoucherView };
  DeleteVoucher: { input: VersionKey; output: Acknowledgement };
  SubmitVoucherForApproval: { input: VersionKey; output: VoucherView };
  ApproveVoucher: { input: VersionKey; output: VoucherView };
  RejectVoucher: { input: VersionKey; output: VoucherView };
  PostVoucher: { input: DocumentAction; output: VoucherView };
  ReverseVoucher: { input: DocumentReversal; output: VoucherView };
}
export type Operation = keyof Operations;
