# SOAP request and response examples

The examples follow the SOAP 1.1 bindings in the captured [CoreWCF WSDLs](Wsdl). Each request lists its endpoint, method, content type,
 SOAP action and required HTTP bearer header. The adjacent response shows the success envelope with illustrative values. 
 Configure the base URL and substitute double-brace variables before sending requests. The importable Postman environment supplies names
 for these variables.

| Service | Operations |
|---|---|
| [Account](Wsdl/Account.wsdl) | [CreateAccount](Account/CreateAccount.http), [GetAccountById](Account/GetAccountById.http), 
[GetAccounts](Account/GetAccounts.http), [UpdateAccount](Account/UpdateAccount.http), [DeleteAccount](Account/DeleteAccount.http) 
|
| [AccountingPeriod](Wsdl/AccountingPeriod.wsdl) | [CreateAccountingPeriod](AccountingPeriod/CreateAccountingPeriod.http), 
[GetAccountingPeriodById](AccountingPeriod/GetAccountingPeriodById.http), [GetAccountingPeriods](AccountingPeriod/GetAccountingPeriods.http),
 [UpdateAccountingPeriod](AccountingPeriod/UpdateAccountingPeriod.http), [DeleteAccountingPeriod](AccountingPeriod/DeleteAccountingPeriod.http) 
 |
 
| [Auth](Wsdl/Auth.wsdl) | [Login](Auth/Login.http), [RefreshToken](Auth/RefreshToken.http), [RevokeToken](Auth/RevokeToken.http), 
[ChangePassword](Auth/ChangePassword.http), [GetCurrentUser](Auth/GetCurrentUser.http) |
| [Customer](Wsdl/Customer.wsdl) | [CreateCustomer](Customer/CreateCustomer.http), [GetCustomerById](Customer/GetCustomerById.http), 
[GetCustomers](Customer/GetCustomers.http), [UpdateCustomer](Customer/UpdateCustomer.http), [DeleteCustomer](Customer/DeleteCustomer.http) 
|
| [Invoice](Wsdl/Invoice.wsdl) | [CreateInvoice](Invoice/CreateInvoice.http), [GetInvoiceById](Invoice/GetInvoiceById.http), 
[GetInvoices](Invoice/GetInvoices.http), [UpdateInvoice](Invoice/UpdateInvoice.http), [DeleteInvoice](Invoice/DeleteInvoice.http), 
[ApproveInvoice](Invoice/ApproveInvoice.http), [IssueInvoice](Invoice/IssueInvoice.http), [CancelInvoice](Invoice/CancelInvoice.http),
 [GetOutstandingInvoices](Invoice/GetOutstandingInvoices.http), [GetInvoicesByCustomer](Invoice/GetInvoicesByCustomer.http), 
 [GetInvoicesBySupplier](Invoice/GetInvoicesBySupplier.http) |
| [Ledger](Wsdl/Ledger.wsdl) | [GetLedgerByAccount](Ledger/GetLedgerByAccount.http), [GetLedgerEntries](Ledger/GetLedgerEntries.http), 
[GetAccountBalance](Ledger/GetAccountBalance.http), [GetOpeningBalance](Ledger/GetOpeningBalance.http), 
[GetClosingBalance](Ledger/GetClosingBalance.http), [GetTrialBalance](Ledger/GetTrialBalance.http), 
[GetGeneralLedgerReport](Ledger/GetGeneralLedgerReport.http) |
| [Organization](Wsdl/Organization.wsdl) | [CreateOrganization](Organization/CreateOrganization.http), 
[GetOrganizationById](Organization/GetOrganizationById.http), [GetOrganizations](Organization/GetOrganizations.http), 
[UpdateOrganization](Organization/UpdateOrganization.http), [DeleteOrganization](Organization/DeleteOrganization.http), 
[CreateAccountingSettings](Organization/CreateAccountingSettings.http), [GetAccountingSettings](Organization/GetAccountingSettings.http),
 [UpdateAccountingSettings](Organization/UpdateAccountingSettings.http), [DeleteAccountingSettings](Organization/DeleteAccountingSettings.http),
 [CreateAccountMapping](Organization/CreateAccountMapping.http), [GetAccountMapping](Organization/GetAccountMapping.http), 
 [GetAccountMappings](Organization/GetAccountMappings.http), [UpdateAccountMapping](Organization/UpdateAccountMapping.http), 
 [DeleteAccountMapping](Organization/DeleteAccountMapping.http) |
| [Payment](Wsdl/Payment.wsdl) | [RecordPayment](Payment/RecordPayment.http), [GetPaymentById](Payment/GetPaymentById.http), 
[GetPayments](Payment/GetPayments.http), [GetPaymentsByInvoice](Payment/GetPaymentsByInvoice.http), [ReversePayment](Payment/ReversePayment.http)
 |
| [Report](Wsdl/Report.wsdl) | [GetBalanceSheet](Report/GetBalanceSheet.http), [GetProfitAndLoss](Report/GetProfitAndLoss.http), 
[GetAccountsReceivableAging](Report/GetAccountsReceivableAging.http), [GetAccountsPayableAging](Report/GetAccountsPayableAging.http),
 [GetCustomerStatement](Report/GetCustomerStatement.http), [GetSupplierStatement](Report/GetSupplierStatement.http), 
 [GetReportTrialBalance](Report/GetReportTrialBalance.http), [GetReportGeneralLedger](Report/GetReportGeneralLedger.http) |
| [Supplier](Wsdl/Supplier.wsdl) | [CreateSupplier](Supplier/CreateSupplier.http), [GetSupplierById](Supplier/GetSupplierById.http),
 [GetSuppliers](Supplier/GetSuppliers.http), [UpdateSupplier](Supplier/UpdateSupplier.http), [DeleteSupplier](Supplier/DeleteSupplier.http) |
| [UserManagement](Wsdl/UserManagement.wsdl) | [CreateUser](UserManagement/CreateUser.http), [GetUserById](UserManagement/GetUserById.http),
 [GetUsers](UserManagement/GetUsers.http), [SetUserRoles](UserManagement/SetUserRoles.http), [RemoveUser](UserManagement/RemoveUser.http) |
| [Voucher](Wsdl/Voucher.wsdl) | [CreateVoucher](Voucher/CreateVoucher.http), [GetVoucherById](Voucher/GetVoucherById.http), 
[GetVouchers](Voucher/GetVouchers.http), [UpdateVoucher](Voucher/UpdateVoucher.http), [DeleteVoucher](Voucher/DeleteVoucher.http),
 [SubmitVoucherForApproval](Voucher/SubmitVoucherForApproval.http), [ApproveVoucher](Voucher/ApproveVoucher.http), 
 [RejectVoucher](Voucher/RejectVoucher.http), [PostVoucher](Voucher/PostVoucher.http), [ReverseVoucher](Voucher/ReverseVoucher.http) |

[Login](Auth/Login.http) and [RefreshToken](Auth/RefreshToken.http) are anonymous. Subsequent calls use the current access token. For a voucher
 lifecycle, run CreateVoucher and SubmitVoucherForApproval under the creator's account. Log in as the finance manager to call ApproveVoucher 
 and PostVoucher. Use the returned version for each operation.

The [Postman collection](Accounting.postman_collection.json) includes all 85 SOAP 1.1 operations, all seven calls on the SOAP 1.2 
ledger endpoint, both health checks, and WSDL requests for all 12 services. It records both tokens and captures returned IDs and versions 
to help chain calls. For a retry, set `idempotencyKey` and, for payments, `paymentReference` to the values used by the original call. 
For a new transaction let the collection generate new keys.

## Test in Postman

1. Import the collection and the [development environment](Accounting.postman_environment.json), then select **Accounting SOAP Development**.
2. Keep `baseUrl` at `http://localhost:8080` for the default Docker stack. Set `password` locally from `SEED_PASSWORD` in the project's 
`.env`. Keep the seeded organization ID for the demo.
3. Set `username` to `viewer` and send **Auth → Login**. Follow it with **GetCurrentUser** and **Account → GetAccounts**. Login populates 
`accessToken` and `refreshToken` automatically.
4. Fill entity IDs from list or create responses before running requests that reference existing records. Set `fromDate` and `toDate` to 
cover the seeded posting dates. Choose a `transactionDate` in an open accounting period when testing writes.
5. Use the **Health and WSDL** folder to check readiness and metadata, and **Ledger (SOAP 1.2)** to test the alternate binding.

Use `superadmin` for user or organization management. For voucher and invoice approval, create the draft with `accountant`, then log in 
as `financemanager` to approve it. Use disposable records for delete, cancel, and reversal requests.

See [fault examples](Faults/README.md) and the [SOAP 1.2 example](Ledger/GetLedgerEntries.Soap12.http).
