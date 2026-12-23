# SOAP surface and UI mappings

The registry is generated from the repository WSDL captures, backend DTOs and SOAP dispatch permissions. The BFF sends the SOAP action exactly as shown in the registry. Ledger requests can use the configured SOAP 1.2 binding at `/soap/v1/LedgerService12.svc`.

| Frontend area | SOAP operations used |
|---|---|
| Login and profile | Login, RefreshToken, RevokeToken, GetCurrentUser, ChangePassword |
| Dashboard | GetBalanceSheet, GetProfitAndLoss, GetAccountsReceivableAging, GetAccountsPayableAging, GetVouchers, GetInvoices, GetOutstandingInvoices, GetAccountMappings, GetAccountBalance, GetAccountingPeriods |
| Chart of accounts | GetAccounts, GetAccountById, CreateAccount, UpdateAccount, DeleteAccount |
| Vouchers | GetVouchers, GetVoucherById, CreateVoucher, UpdateVoucher, DeleteVoucher, SubmitVoucherForApproval, ApproveVoucher, RejectVoucher, PostVoucher, ReverseVoucher |
| Invoices | GetInvoices, GetOutstandingInvoices, GetInvoiceById, CreateInvoice, UpdateInvoice, DeleteInvoice, ApproveInvoice, IssueInvoice, CancelInvoice |
| Payments | GetPayments, GetPaymentsByInvoice, GetPaymentById, RecordPayment, ReversePayment |
| Ledger and reports | GetGeneralLedgerReport, GetReportGeneralLedger, GetReportTrialBalance, GetBalanceSheet, GetProfitAndLoss, GetAccountsReceivableAging, GetAccountsPayableAging, GetCustomerStatement, GetSupplierStatement |
| Master data and user administration | Organization, Customer, Supplier, AccountingPeriod and UserManagement operations below |
| Settings and mappings | Accounting settings and account mapping operations below |

The full contract map identifies operations with a workspace or session flow and operations available through the allowlisted BFF for future client views.

| Operation | Endpoint | Permission | Frontend use |
|---|---|---|---|
| CreateAccount | `/soap/v1/AccountService.svc` | `Accounts.Create` | Workspace or session |
| GetAccountById | `/soap/v1/AccountService.svc` | `Accounts.Read` | Workspace or session |
| GetAccounts | `/soap/v1/AccountService.svc` | `Accounts.Read` | Workspace or session |
| UpdateAccount | `/soap/v1/AccountService.svc` | `Accounts.Update` | Workspace or session |
| DeleteAccount | `/soap/v1/AccountService.svc` | `Accounts.Delete` | Workspace or session |
| CreateAccountingPeriod | `/soap/v1/AccountingPeriodService.svc` | `AccountingPeriods.Manage` | Workspace or session |
| GetAccountingPeriodById | `/soap/v1/AccountingPeriodService.svc` | `AccountingPeriods.Read` | Workspace or session |
| GetAccountingPeriods | `/soap/v1/AccountingPeriodService.svc` | `AccountingPeriods.Read` | Workspace or session |
| UpdateAccountingPeriod | `/soap/v1/AccountingPeriodService.svc` | `AccountingPeriods.Manage` | Workspace or session |
| DeleteAccountingPeriod | `/soap/v1/AccountingPeriodService.svc` | `AccountingPeriods.Manage` | Workspace or session |
| Login | `/soap/v1/AuthService.svc` | `Anonymous` | Workspace or session |
| RefreshToken | `/soap/v1/AuthService.svc` | `Anonymous` | Workspace or session |
| RevokeToken | `/soap/v1/AuthService.svc` | `Authenticated` | Workspace or session |
| ChangePassword | `/soap/v1/AuthService.svc` | `Authenticated` | Workspace or session |
| GetCurrentUser | `/soap/v1/AuthService.svc` | `Authenticated` | Workspace or session |
| CreateCustomer | `/soap/v1/CustomerService.svc` | `Customers.Manage` | Workspace or session |
| GetCustomerById | `/soap/v1/CustomerService.svc` | `Customers.Read` | Workspace or session |
| GetCustomers | `/soap/v1/CustomerService.svc` | `Customers.Read` | Workspace or session |
| UpdateCustomer | `/soap/v1/CustomerService.svc` | `Customers.Manage` | Workspace or session |
| DeleteCustomer | `/soap/v1/CustomerService.svc` | `Customers.Manage` | Workspace or session |
| CreateInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Create` | Workspace or session |
| GetInvoiceById | `/soap/v1/InvoiceService.svc` | `Invoices.Read` | Workspace or session |
| GetInvoices | `/soap/v1/InvoiceService.svc` | `Invoices.Read` | Workspace or session |
| UpdateInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Update` | Workspace or session |
| DeleteInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Delete` | Workspace or session |
| ApproveInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Approve` | Workspace or session |
| IssueInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Issue` | Workspace or session |
| CancelInvoice | `/soap/v1/InvoiceService.svc` | `Invoices.Cancel` | Workspace or session |
| GetOutstandingInvoices | `/soap/v1/InvoiceService.svc` | `Invoices.Read` | Workspace or session |
| GetInvoicesByCustomer | `/soap/v1/InvoiceService.svc` | `Invoices.Read` | BFF only |
| GetInvoicesBySupplier | `/soap/v1/InvoiceService.svc` | `Invoices.Read` | BFF only |
| GetLedgerByAccount | `/soap/v1/LedgerService.svc` | `Ledger.Read` | BFF only |
| GetLedgerEntries | `/soap/v1/LedgerService.svc` | `Ledger.Read` | BFF only |
| GetAccountBalance | `/soap/v1/LedgerService.svc` | `Ledger.Read` | Workspace or session |
| GetOpeningBalance | `/soap/v1/LedgerService.svc` | `Ledger.Read` | BFF only |
| GetClosingBalance | `/soap/v1/LedgerService.svc` | `Ledger.Read` | BFF only |
| GetTrialBalance | `/soap/v1/LedgerService.svc` | `Ledger.Read` | BFF only |
| GetGeneralLedgerReport | `/soap/v1/LedgerService.svc` | `Ledger.Read` | Workspace or session |
| CreateOrganization | `/soap/v1/OrganizationService.svc` | `Organizations.Create` | Workspace or session |
| GetOrganizationById | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| GetOrganizations | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| UpdateOrganization | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| DeleteOrganization | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| CreateAccountingSettings | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| GetAccountingSettings | `/soap/v1/OrganizationService.svc` | `Settings.Read` | Workspace or session |
| UpdateAccountingSettings | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| DeleteAccountingSettings | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| CreateAccountMapping | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| GetAccountMapping | `/soap/v1/OrganizationService.svc` | `Settings.Read` | Workspace or session |
| GetAccountMappings | `/soap/v1/OrganizationService.svc` | `Settings.Read` | Workspace or session |
| UpdateAccountMapping | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| DeleteAccountMapping | `/soap/v1/OrganizationService.svc` | `Organizations.Manage` | Workspace or session |
| RecordPayment | `/soap/v1/PaymentService.svc` | `Payments.Create` | Workspace or session |
| GetPaymentById | `/soap/v1/PaymentService.svc` | `Payments.Read` | Workspace or session |
| GetPayments | `/soap/v1/PaymentService.svc` | `Payments.Read` | Workspace or session |
| GetPaymentsByInvoice | `/soap/v1/PaymentService.svc` | `Payments.Read` | Workspace or session |
| ReversePayment | `/soap/v1/PaymentService.svc` | `Payments.Reverse` | Workspace or session |
| GetBalanceSheet | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetProfitAndLoss | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetAccountsReceivableAging | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetAccountsPayableAging | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetCustomerStatement | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetSupplierStatement | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetReportTrialBalance | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| GetReportGeneralLedger | `/soap/v1/ReportService.svc` | `Reports.Read` | Workspace or session |
| CreateSupplier | `/soap/v1/SupplierService.svc` | `Suppliers.Manage` | Workspace or session |
| GetSupplierById | `/soap/v1/SupplierService.svc` | `Suppliers.Read` | Workspace or session |
| GetSuppliers | `/soap/v1/SupplierService.svc` | `Suppliers.Read` | Workspace or session |
| UpdateSupplier | `/soap/v1/SupplierService.svc` | `Suppliers.Manage` | Workspace or session |
| DeleteSupplier | `/soap/v1/SupplierService.svc` | `Suppliers.Manage` | Workspace or session |
| CreateUser | `/soap/v1/UserManagementService.svc` | `Users.Manage` | Workspace or session |
| GetUserById | `/soap/v1/UserManagementService.svc` | `Users.Read` | Workspace or session |
| GetUsers | `/soap/v1/UserManagementService.svc` | `Users.Read` | Workspace or session |
| SetUserRoles | `/soap/v1/UserManagementService.svc` | `Users.Manage` | Workspace or session |
| RemoveUser | `/soap/v1/UserManagementService.svc` | `Users.Manage` | Workspace or session |
| CreateVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Create` | Workspace or session |
| GetVoucherById | `/soap/v1/VoucherService.svc` | `Vouchers.Read` | Workspace or session |
| GetVouchers | `/soap/v1/VoucherService.svc` | `Vouchers.Read` | Workspace or session |
| UpdateVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Update` | Workspace or session |
| DeleteVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Delete` | Workspace or session |
| SubmitVoucherForApproval | `/soap/v1/VoucherService.svc` | `Vouchers.Update` | Workspace or session |
| ApproveVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Approve` | Workspace or session |
| RejectVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Approve` | Workspace or session |
| PostVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Post` | Workspace or session |
| ReverseVoucher | `/soap/v1/VoucherService.svc` | `Vouchers.Reverse` | Workspace or session |
