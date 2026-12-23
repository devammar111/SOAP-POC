import type { Operation } from "@/lib/soap/generated/contracts";

export interface Module {
  title: string;
  path: string;
  list: Operation;
  detail?: Operation;
  create?: Operation;
  update?: Operation;
  remove?: Operation;
  columns: string[];
  fixed?: Record<string, unknown>;
  filters?: string[];
  key?: string;
  keyField?: string;
  formDefaults?: Record<string, unknown>;
  description?: string;
}
const accounts: Module = {
  title: "Chart of accounts",
  path: "/accounts",
  list: "GetAccounts",
  detail: "GetAccountById",
  create: "CreateAccount",
  update: "UpdateAccount",
  remove: "DeleteAccount",
  columns: [
    "AccountCode",
    "AccountName",
    "AccountType",
    "ParentAccountId",
    "IsPostingAccount",
    "IsActive",
    "CreatedAt",
  ],
  filters: ["Search", "AccountType", "IsActive", "SortBy", "Descending", "ParentAccountId"],
};
const vouchers: Module = {
  title: "All vouchers",
  path: "/vouchers",
  list: "GetVouchers",
  detail: "GetVoucherById",
  create: "CreateVoucher",
  update: "UpdateVoucher",
  remove: "DeleteVoucher",
  columns: [
    "VoucherNumber",
    "VoucherType",
    "VoucherDate",
    "ReferenceNumber",
    "TotalDebit",
    "TotalCredit",
    "Status",
  ],
  filters: ["Status", "VoucherType", "From", "To", "ReferenceNumber"],
};
const invoices: Module = {
  title: "Invoices",
  path: "/invoices",
  list: "GetInvoices",
  detail: "GetInvoiceById",
  create: "CreateInvoice",
  update: "UpdateInvoice",
  remove: "DeleteInvoice",
  columns: [
    "InvoiceNumber",
    "InvoiceDate",
    "DueDate",
    "InvoiceType",
    "TotalAmount",
    "PaidAmount",
    "OutstandingAmount",
    "Status",
  ],
  filters: ["InvoiceType", "Status", "From", "To", "PartyId"],
};
const payments: Module = {
  title: "Payments",
  path: "/payments",
  list: "GetPayments",
  detail: "GetPaymentById",
  create: "RecordPayment",
  columns: ["PaymentNumber", "PaymentDate", "PaymentMethod", "ReferenceNumber", "Amount", "Status"],
  filters: ["InvoiceId", "Status", "From", "To"],
};
export const modules: Record<string, Module> = {
  accounts,
  vouchers,
  invoices,
  payments,
  "vouchers/journal": {
    ...vouchers,
    title: "Journal vouchers",
    path: "/vouchers/journal",
    fixed: { VoucherType: "Journal" },
    formDefaults: { VoucherType: "Journal" },
  },
  "vouchers/payment": {
    ...vouchers,
    title: "Payment vouchers",
    path: "/vouchers/payment",
    fixed: { VoucherType: "Payment" },
    formDefaults: { VoucherType: "Payment" },
  },
  "vouchers/receipt": {
    ...vouchers,
    title: "Receipt vouchers",
    path: "/vouchers/receipt",
    fixed: { VoucherType: "Receipt" },
    formDefaults: { VoucherType: "Receipt" },
  },
  "vouchers/contra": {
    ...vouchers,
    title: "Contra vouchers",
    path: "/vouchers/contra",
    fixed: { VoucherType: "Contra" },
    formDefaults: { VoucherType: "Contra" },
  },
  "vouchers/approvals": {
    ...vouchers,
    title: "Voucher approvals",
    path: "/vouchers/approvals",
    fixed: { Status: "PendingApproval" },
    create: undefined,
  },
  "invoices/sales": {
    ...invoices,
    title: "Sales invoices",
    path: "/invoices/sales",
    fixed: { InvoiceType: "Sales" },
    formDefaults: { InvoiceType: "Sales" },
  },
  "invoices/purchases": {
    ...invoices,
    title: "Purchase invoices",
    path: "/invoices/purchases",
    fixed: { InvoiceType: "Purchase" },
    formDefaults: { InvoiceType: "Purchase" },
  },
  "invoices/outstanding": {
    ...invoices,
    title: "Outstanding invoices",
    path: "/invoices/outstanding",
    list: "GetOutstandingInvoices",
    create: undefined,
  },
  customers: {
    title: "Customers",
    path: "/customers",
    list: "GetCustomers",
    detail: "GetCustomerById",
    create: "CreateCustomer",
    update: "UpdateCustomer",
    remove: "DeleteCustomer",
    columns: ["Code", "Name", "Email"],
    filters: ["Search"],
  },
  suppliers: {
    title: "Suppliers",
    path: "/suppliers",
    list: "GetSuppliers",
    detail: "GetSupplierById",
    create: "CreateSupplier",
    update: "UpdateSupplier",
    remove: "DeleteSupplier",
    columns: ["Code", "Name", "Email"],
    filters: ["Search"],
  },
  organizations: {
    title: "Organizations",
    path: "/organizations",
    list: "GetOrganizations",
    detail: "GetOrganizationById",
    create: "CreateOrganization",
    update: "UpdateOrganization",
    remove: "DeleteOrganization",
    columns: ["Name", "Id"],
    filters: ["Search"],
  },
  users: {
    title: "Users",
    path: "/users",
    list: "GetUsers",
    detail: "GetUserById",
    create: "CreateUser",
    update: "SetUserRoles",
    remove: "RemoveUser",
    columns: ["Username", "Email", "Roles", "Permissions"],
    filters: ["Search"],
    key: "UserId",
  },
  "accounting-periods": {
    title: "Accounting periods",
    path: "/accounting-periods",
    list: "GetAccountingPeriods",
    detail: "GetAccountingPeriodById",
    create: "CreateAccountingPeriod",
    update: "UpdateAccountingPeriod",
    remove: "DeleteAccountingPeriod",
    columns: ["Name", "StartDate", "EndDate", "IsClosed"],
    filters: ["Search"],
  },
  "settings/mappings": {
    title: "Account mappings",
    path: "/settings/mappings",
    list: "GetAccountMappings",
    detail: "GetAccountMapping",
    create: "CreateAccountMapping",
    update: "UpdateAccountMapping",
    remove: "DeleteAccountMapping",
    columns: ["MappingType", "AccountId"],
    key: "MappingType",
    keyField: "MappingType",
  },
  "settings/accounting": {
    title: "Accounting settings",
    path: "/settings/accounting",
    list: "GetAccountingSettings",
    create: "CreateAccountingSettings",
    update: "UpdateAccountingSettings",
    remove: "DeleteAccountingSettings",
    columns: ["BaseCurrency", "OrganizationId"],
    key: "OrganizationId",
  },
};

export const reports = {
  "balance-sheet": { title: "Balance sheet", operation: "GetBalanceSheet" },
  "profit-and-loss": { title: "Profit and loss", operation: "GetProfitAndLoss" },
  "general-ledger": { title: "General ledger report", operation: "GetReportGeneralLedger" },
  "trial-balance": { title: "Trial balance", operation: "GetReportTrialBalance" },
  "receivables-aging": { title: "Receivables aging", operation: "GetAccountsReceivableAging" },
  "payables-aging": { title: "Payables aging", operation: "GetAccountsPayableAging" },
  "customer-statement": { title: "Customer statement", operation: "GetCustomerStatement" },
  "supplier-statement": { title: "Supplier statement", operation: "GetSupplierStatement" },
} as const;
