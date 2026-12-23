using System.Xml;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;

namespace Accounting.SoapApi.Services;

internal static class ServiceRegistry
{
    public const int MaxMessageSize = 1024 * 1024;

    public static readonly IReadOnlyDictionary<string, string> Permissions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["urn:accounting:auth:v1/Login"] = "Anonymous",
        ["urn:accounting:auth:v1/RefreshToken"] = "Anonymous",
        ["urn:accounting:auth:v1/RevokeToken"] = "Authenticated",
        ["urn:accounting:auth:v1/ChangePassword"] = "Authenticated",
        ["urn:accounting:auth:v1/GetCurrentUser"] = "Authenticated",
        ["urn:accounting:users:v1/CreateUser"] = "Users.Manage",
        ["urn:accounting:users:v1/GetUserById"] = "Users.Read",
        ["urn:accounting:users:v1/GetUsers"] = "Users.Read",
        ["urn:accounting:users:v1/SetUserRoles"] = "Users.Manage",
        ["urn:accounting:users:v1/RemoveUser"] = "Users.Manage",
        ["urn:accounting:organizations:v1/CreateOrganization"] = "Organizations.Create",
        ["urn:accounting:organizations:v1/GetOrganizationById"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/GetOrganizations"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/UpdateOrganization"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/DeleteOrganization"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/CreateAccountingSettings"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/GetAccountingSettings"] = "Settings.Read",
        ["urn:accounting:organizations:v1/UpdateAccountingSettings"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/DeleteAccountingSettings"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/CreateAccountMapping"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/GetAccountMapping"] = "Settings.Read",
        ["urn:accounting:organizations:v1/GetAccountMappings"] = "Settings.Read",
        ["urn:accounting:organizations:v1/UpdateAccountMapping"] = "Organizations.Manage",
        ["urn:accounting:organizations:v1/DeleteAccountMapping"] = "Organizations.Manage",
        ["urn:accounting:accounts:v1/CreateAccount"] = "Accounts.Create",
        ["urn:accounting:accounts:v1/GetAccountById"] = "Accounts.Read",
        ["urn:accounting:accounts:v1/GetAccounts"] = "Accounts.Read",
        ["urn:accounting:accounts:v1/UpdateAccount"] = "Accounts.Update",
        ["urn:accounting:accounts:v1/DeleteAccount"] = "Accounts.Delete",
        ["urn:accounting:vouchers:v1/CreateVoucher"] = "Vouchers.Create",
        ["urn:accounting:vouchers:v1/GetVoucherById"] = "Vouchers.Read",
        ["urn:accounting:vouchers:v1/GetVouchers"] = "Vouchers.Read",
        ["urn:accounting:vouchers:v1/UpdateVoucher"] = "Vouchers.Update",
        ["urn:accounting:vouchers:v1/DeleteVoucher"] = "Vouchers.Delete",
        ["urn:accounting:vouchers:v1/SubmitVoucherForApproval"] = "Vouchers.Update",
        ["urn:accounting:vouchers:v1/ApproveVoucher"] = "Vouchers.Approve",
        ["urn:accounting:vouchers:v1/RejectVoucher"] = "Vouchers.Approve",
        ["urn:accounting:vouchers:v1/PostVoucher"] = "Vouchers.Post",
        ["urn:accounting:vouchers:v1/ReverseVoucher"] = "Vouchers.Reverse",
        ["urn:accounting:ledger:v1/GetLedgerByAccount"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetLedgerEntries"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetAccountBalance"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetOpeningBalance"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetClosingBalance"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetTrialBalance"] = "Ledger.Read",
        ["urn:accounting:ledger:v1/GetGeneralLedgerReport"] = "Ledger.Read",
        ["urn:accounting:invoices:v1/CreateInvoice"] = "Invoices.Create",
        ["urn:accounting:invoices:v1/GetInvoiceById"] = "Invoices.Read",
        ["urn:accounting:invoices:v1/GetInvoices"] = "Invoices.Read",
        ["urn:accounting:invoices:v1/UpdateInvoice"] = "Invoices.Update",
        ["urn:accounting:invoices:v1/DeleteInvoice"] = "Invoices.Delete",
        ["urn:accounting:invoices:v1/ApproveInvoice"] = "Invoices.Approve",
        ["urn:accounting:invoices:v1/IssueInvoice"] = "Invoices.Issue",
        ["urn:accounting:invoices:v1/CancelInvoice"] = "Invoices.Cancel",
        ["urn:accounting:invoices:v1/GetOutstandingInvoices"] = "Invoices.Read",
        ["urn:accounting:invoices:v1/GetInvoicesByCustomer"] = "Invoices.Read",
        ["urn:accounting:invoices:v1/GetInvoicesBySupplier"] = "Invoices.Read",
        ["urn:accounting:payments:v1/RecordPayment"] = "Payments.Create",
        ["urn:accounting:payments:v1/GetPaymentById"] = "Payments.Read",
        ["urn:accounting:payments:v1/GetPayments"] = "Payments.Read",
        ["urn:accounting:payments:v1/GetPaymentsByInvoice"] = "Payments.Read",
        ["urn:accounting:payments:v1/ReversePayment"] = "Payments.Reverse",
        ["urn:accounting:customers:v1/CreateCustomer"] = "Customers.Manage",
        ["urn:accounting:customers:v1/GetCustomerById"] = "Customers.Read",
        ["urn:accounting:customers:v1/GetCustomers"] = "Customers.Read",
        ["urn:accounting:customers:v1/UpdateCustomer"] = "Customers.Manage",
        ["urn:accounting:customers:v1/DeleteCustomer"] = "Customers.Manage",
        ["urn:accounting:suppliers:v1/CreateSupplier"] = "Suppliers.Manage",
        ["urn:accounting:suppliers:v1/GetSupplierById"] = "Suppliers.Read",
        ["urn:accounting:suppliers:v1/GetSuppliers"] = "Suppliers.Read",
        ["urn:accounting:suppliers:v1/UpdateSupplier"] = "Suppliers.Manage",
        ["urn:accounting:suppliers:v1/DeleteSupplier"] = "Suppliers.Manage",
        ["urn:accounting:periods:v1/CreateAccountingPeriod"] = "AccountingPeriods.Manage",
        ["urn:accounting:periods:v1/GetAccountingPeriodById"] = "AccountingPeriods.Read",
        ["urn:accounting:periods:v1/GetAccountingPeriods"] = "AccountingPeriods.Read",
        ["urn:accounting:periods:v1/UpdateAccountingPeriod"] = "AccountingPeriods.Manage",
        ["urn:accounting:periods:v1/DeleteAccountingPeriod"] = "AccountingPeriods.Manage",
        ["urn:accounting:reports:v1/GetBalanceSheet"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetProfitAndLoss"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetAccountsReceivableAging"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetAccountsPayableAging"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetCustomerStatement"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetSupplierStatement"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetReportTrialBalance"] = "Reports.Read",
        ["urn:accounting:reports:v1/GetReportGeneralLedger"] = "Reports.Read"
    };

    public static void RegisterImplementations(IServiceCollection services)
    {
        services.AddScoped<AuthSoapService>();
        services.AddScoped<UserManagementSoapService>();
        services.AddScoped<OrganizationSoapService>();
        services.AddScoped<AccountSoapService>();
        services.AddScoped<VoucherSoapService>();
        services.AddScoped<LedgerSoapService>();
        services.AddScoped<InvoiceSoapService>();
        services.AddScoped<PaymentSoapService>();
        services.AddScoped<CustomerSoapService>();
        services.AddScoped<SupplierSoapService>();
        services.AddScoped<AccountingPeriodSoapService>();
        services.AddScoped<ReportSoapService>();
    }

    public static void RegisterServices(IServiceBuilder services, bool tls)
    {
        var basic = new BasicHttpBinding(tls ? BasicHttpSecurityMode.Transport : BasicHttpSecurityMode.None)
        {
            MaxReceivedMessageSize = MaxMessageSize,
            MaxBufferSize = MaxMessageSize,
            ReaderQuotas = Quotas(),
            ReceiveTimeout = TimeSpan.FromSeconds(30),
            SendTimeout = TimeSpan.FromSeconds(30)
        };
        Add<AuthSoapService, IAuthSoapService>(services, basic, "Auth");
        Add<UserManagementSoapService, IUserManagementSoapService>(services, basic, "UserManagement");
        Add<OrganizationSoapService, IOrganizationSoapService>(services, basic, "Organization");
        Add<AccountSoapService, IAccountSoapService>(services, basic, "Account");
        Add<VoucherSoapService, IVoucherSoapService>(services, basic, "Voucher");
        Add<LedgerSoapService, ILedgerSoapService>(services, basic, "Ledger");
        Add<InvoiceSoapService, IInvoiceSoapService>(services, basic, "Invoice");
        Add<PaymentSoapService, IPaymentSoapService>(services, basic, "Payment");
        Add<CustomerSoapService, ICustomerSoapService>(services, basic, "Customer");
        Add<SupplierSoapService, ISupplierSoapService>(services, basic, "Supplier");
        Add<AccountingPeriodSoapService, IAccountingPeriodSoapService>(services, basic, "AccountingPeriod");
        Add<ReportSoapService, IReportSoapService>(services, basic, "Report");
        var encoding = new TextMessageEncodingBindingElement(MessageVersion.Soap12WSAddressing10, System.Text.Encoding.UTF8)
        {
            ReaderQuotas = Quotas()
        };
        HttpTransportBindingElement transport = tls ? new HttpsTransportBindingElement() : new HttpTransportBindingElement();
        transport.MaxReceivedMessageSize = MaxMessageSize;
        transport.MaxBufferSize = MaxMessageSize;
        var soap12 = new CustomBinding(encoding, transport)
        {
            SendTimeout = TimeSpan.FromSeconds(30),
            ReceiveTimeout = TimeSpan.FromSeconds(30)
        };
        services.AddServiceEndpoint<LedgerSoapService, ILedgerSoapService>(soap12, "/soap/v1/LedgerService12.svc");
    }

    private static void Add<TService, TContract>(IServiceBuilder app, Binding binding, string name) where TService : class
    {
        app.AddService<TService>();
        app.AddServiceEndpoint<TService, TContract>(binding, $"/soap/v1/{name}Service.svc");
    }

    private static XmlDictionaryReaderQuotas Quotas() => new()
    {
        MaxDepth = 32,
        MaxStringContentLength = 16_384,
        MaxArrayLength = 1024,
        MaxBytesPerRead = 4096,
        MaxNameTableCharCount = 16_384
    };
}
