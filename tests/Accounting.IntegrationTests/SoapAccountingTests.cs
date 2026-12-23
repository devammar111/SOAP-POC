using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;
using Wire = Accounting.SoapApi.Contracts;

namespace Accounting.IntegrationTests;

public sealed class SoapAccountingTests(SoapFixture soap) : IClassFixture<SoapFixture>
{
    private const string Date = "2026-06-01";
    private const string Day2 = "2026-06-02";
    private const string Day3 = "2026-06-03";

    [Fact]
    public async Task Login_validates_credentials_and_current_user_claims()
    {
        (await soap.Login("viewer", "invalid")).Fault("UNAUTHENTICATED");
        var response = (await soap.Login("viewer@example.test", soap.Password)).Success();
        Assert.Equal("Bearer", response.Value("TokenType"));
        Assert.Equal(SoapFixture.SeedOrg, response.Value("OrganizationId"));
        Assert.Equal("viewer", response.Value("Username"));
        var current = (await soap.Send("Auth", "auth", "GetCurrentUser", new Wire.EmptyInput(), response.Value("AccessToken"))).Success();
        Assert.Equal(response.Value("UserId"), current.Value("UserId"));
        Assert.Contains("Viewer", current.Value("Roles"));
    }

    [Fact]
    public async Task Refresh_rotates_tokens_and_management_can_revoke_them()
    {
        var start = (await soap.Login("auditor", soap.Password)).Success();
        var input = new Wire.RefreshInput { RefreshToken = start.Value("RefreshToken") };
        var rotated = (await soap.Send("Auth", "auth", "RefreshToken", input)).Success();
        Assert.NotEqual(input.RefreshToken, rotated.Value("RefreshToken"));
        (await soap.Send("Auth", "auth", "RefreshToken", input)).Fault("UNAUTHENTICATED");
        input.RefreshToken = rotated.Value("RefreshToken");
        (await soap.Send("Auth", "auth", "RevokeToken", input, rotated.Value("AccessToken"))).Success();
        (await soap.Send("Auth", "auth", "RefreshToken", input)).Fault("UNAUTHENTICATED");
    }

    [Fact]
    public async Task Dispatch_enforces_anonymous_invalid_expired_and_permission_faults()
    {
        var list = new Wire.AccountFilter { Page = 1 };
        (await soap.Send("Account", "accounts", "GetAccounts", list)).Fault("UNAUTHENTICATED");
        (await soap.Send("Account", "accounts", "GetAccounts", list, "invalid")).Fault("UNAUTHENTICATED");
        var access = await soap.Token("viewer");
        var valid = new JsonWebToken(access);
        var expired = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = valid.Issuer,
            Audience = valid.Audiences.Single(),
            IssuedAt = DateTime.UtcNow.AddMinutes(-10),
            NotBefore = DateTime.UtcNow.AddMinutes(-10),
            Expires = DateTime.UtcNow.AddMinutes(-5),
            Claims = valid.Claims.Where(claim => claim.Type is "sub" or "org" or "sst" or "role")
                .GroupBy(claim => claim.Type).ToDictionary(group => group.Key, group => (object)group.First().Value),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(soap.SigningKey)),
                SecurityAlgorithms.HmacSha256)
        });
        (await soap.Send("Account", "accounts", "GetAccounts", list, expired)).Fault("UNAUTHENTICATED");
        (await soap.Send("Account", "accounts", "GetAccounts", list, access)).Success();
        (await soap.Send("Account", "accounts", "CreateAccount", Account("WRITE", "Asset"), access)).Fault("FORBIDDEN");
        (await soap.Send("Organization", "organizations", "CreateOrganization", new Wire.OrganizationInput { Name = "Denied" },
            await soap.Token("admin"))).Fault("FORBIDDEN");
    }

    [Fact]
    public async Task Wsdl_health_and_SOAP_12_addressing_are_live()
    {
        foreach (var name in new[] { "Auth", "UserManagement", "Organization", "Account", "Voucher", "Ledger", "Invoice",
            "Payment", "Customer", "Supplier", "AccountingPeriod", "Report" })
        {
            var wsdl = XDocument.Parse(await soap.Client.GetStringAsync($"/soap/v1/{name}Service.svc?singleWsdl", TestContext.Current.CancellationToken));
            Assert.Contains(wsdl.Descendants(), element => (string?)element.Attribute("name") == $"I{name}SoapService");
        }
        Assert.Equal("Healthy", await soap.Client.GetStringAsync("/health/ready", TestContext.Current.CancellationToken));

        XNamespace version = "http://www.w3.org/2003/05/soap-envelope";
        XNamespace address = "http://www.w3.org/2005/08/addressing";
        XNamespace ledger = "urn:accounting:ledger:v1";
        var uri = new Uri(soap.Client.BaseAddress!, "/soap/v1/LedgerService12.svc");
        var envelope = new XElement(version + "Envelope",
            new XElement(version + "Header", new XElement(address + "To", uri.AbsoluteUri),
                new XElement(address + "MessageID", $"urn:uuid:{Guid.NewGuid():D}"),
                new XElement(address + "Action", ledger.NamespaceName + "/GetLedgerEntries")),
            new XElement(version + "Body", new XElement(ledger + "GetLedgerEntries", new XElement(ledger + "request"))));
        using var message = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(envelope.ToString(), Encoding.UTF8, "application/soap+xml")
        };
        message.Headers.Authorization = new("Bearer", await soap.Token("viewer"));
        using var response = await soap.Client.SendAsync(message, TestContext.Current.CancellationToken);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, content);
        Assert.Equal(version + "Envelope", XDocument.Parse(content).Root!.Name);
    }

    [Fact]
    public async Task Account_crud_search_hierarchy_and_tenant_isolation()
    {
        var tenant = await NewTenant();
        var parent = (await Accounts("CreateAccount", Account("1000", "Asset", posting: false), tenant.Owner)).Success();
        var input = Account("1010", "Asset", parent.Value("Id"));
        var account = (await Accounts("CreateAccount", input, tenant.Owner)).Success();
        var key = Key(account);
        (await Accounts("GetAccountById", key, await soap.Token("viewer"))).Fault("RESOURCE_NOT_FOUND");
        (await Accounts("GetAccountById", key, tenant.Owner)).Success();
        (await Accounts("CreateAccount", input, tenant.Owner)).Fault("DUPLICATE_RESOURCE");
        (await Accounts("DeleteAccount", Key(parent), tenant.Owner)).Fault("INVALID_ACCOUNT");
        input.AccountName = "Cash renamed";
        (await Accounts("UpdateAccount", new Wire.AccountChange { Id = key.Id, Account = input }, tenant.Owner)).Success();
        var list = (await Accounts("GetAccounts", new Wire.AccountFilter
        {
            ParentAccountId = parent.Value("Id"), Search = "renamed", SortBy = "AccountName", PageSize = 1
        }, tenant.Owner)).Success();
        Assert.Equal("1", list.Value("TotalCount"));
        (await Accounts("DeleteAccount", key, tenant.Owner)).Success();
        (await Accounts("GetAccountById", key, tenant.Owner)).Fault("RESOURCE_NOT_FOUND");
    }

    [Fact]
    public async Task Voucher_lifecycle_checks_version_separation_period_idempotency_and_generates_immutable_ledger()
    {
        var tenant = await NewTenant();
        var cash = await NewAccount("1000", "Asset", tenant.Owner);
        var equity = await NewAccount("3000", "Equity", tenant.Owner);
        var period = await NewPeriod(tenant.Owner, true);
        var unbalanced = (await Vouchers("CreateVoucher", Journal(cash, equity, 100, 99), tenant.Owner)).Success();
        (await Vouchers("SubmitVoucherForApproval", Version(unbalanced), tenant.Owner)).Fault("UNBALANCED_VOUCHER");
        var invalid = Journal(cash, equity, 100, 100);
        invalid.Entries[0].CreditAmount = 1;
        (await Vouchers("CreateVoucher", invalid, tenant.Owner)).Fault("INVALID_ACCOUNT");
        var draft = (await Vouchers("CreateVoucher", Journal(cash, equity, 100, 100), tenant.Owner)).Success();
        var submitted = (await Vouchers("SubmitVoucherForApproval", Version(draft), tenant.Owner)).Success();
        (await Vouchers("ApproveVoucher", Version(draft), tenant.Finance)).Fault("CONCURRENCY_CONFLICT");
        (await Vouchers("ApproveVoucher", Version(submitted), tenant.Owner)).Fault("FORBIDDEN");
        var approved = (await Vouchers("ApproveVoucher", Version(submitted), tenant.Finance)).Success();
        var post = Action(approved, "post");
        (await Vouchers("PostVoucher", post, tenant.Finance)).Fault("ACCOUNTING_PERIOD_CLOSED");
        var before = (await Vouchers("GetVoucherById", Key(draft), tenant.Owner)).Success();
        Assert.Equal("Approved", before.Value("Status"));
        var empty = (await Ledger("GetLedgerEntries", new Wire.LedgerFilter(), tenant.Owner)).Success();
        Assert.Equal("0", empty.Value("TotalCount"));
        await SetPeriod(period, false, tenant.Owner);
        var posted = (await Vouchers("PostVoucher", post, tenant.Finance)).Success();
        Assert.Equal("Posted", posted.Value("Status"));
        Assert.Equal(posted.Value("Id"), (await Vouchers("PostVoucher", post, tenant.Finance)).Success().Value("Id"));
        (await Vouchers("PostVoucher", Action(posted, "different-key"), tenant.Finance)).Fault("DUPLICATE_TRANSACTION");
        (await Vouchers("DeleteVoucher", Version(posted), tenant.Owner)).Fault("INVALID_VOUCHER_STATUS");
        (await Accounts("DeleteAccount", new Wire.EntityKey { Id = cash }, tenant.Owner)).Fault("INVALID_ACCOUNT");
        var ledger = (await Ledger("GetLedgerEntries", new Wire.LedgerFilter(), tenant.Owner)).Success();
        Assert.Equal("2", ledger.Value("TotalCount"));
        var balance = (await Ledger("GetAccountBalance", new Wire.BalanceInput { AccountId = cash, From = Day2, To = Day3 },
            tenant.Owner)).Success();
        Assert.Equal(100m, balance.Amount("OpeningBalance"));
        Assert.Equal(100m, balance.Amount("ClosingBalance"));
        var trial = (await Ledger("GetTrialBalance", new Wire.DateRange { From = Date, To = Day3 }, tenant.Owner)).Success();
        Assert.Equal(100m, trial.Amount("TotalDebit"));
        Assert.Equal(trial.Amount("TotalDebit"), trial.Amount("TotalCredit"));
        var reversing = (await Vouchers("ReverseVoucher", Reverse(posted, Day2, "reverse"), tenant.Finance)).Success();
        Assert.Equal(posted.Value("Id"), reversing.Value("ReversalOfVoucherId"));
        balance = (await Ledger("GetAccountBalance", new Wire.BalanceInput { AccountId = cash, From = Day2, To = Day3 },
            tenant.Owner)).Success();
        Assert.Equal(100m, balance.Amount("PeriodCredit"));
        Assert.Equal(0m, balance.Amount("ClosingBalance"));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => UpdateLedger(tenant.Org));
    }

    [Fact]
    public async Task Invoice_and_payment_workflows_post_atomically_and_reports_respect_historical_reversals()
    {
        var tenant = await NewTenant();
        var cash = await NewAccount("1000", "Asset", tenant.Owner);
        var receivable = await NewAccount("1100", "Asset", tenant.Owner);
        var outputTax = await NewAccount("2100", "Liability", tenant.Owner);
        var sales = await NewAccount("4100", "Revenue", tenant.Owner);
        var period = await NewPeriod(tenant.Owner, false);
        await Map(tenant.Owner, "Cash", cash);
        await Map(tenant.Owner, "Receivables", receivable);
        await Map(tenant.Owner, "OutputTax", outputTax);
        var customer = (await soap.Send("Customer", "customers", "CreateCustomer", new Wire.PartyInput
        {
            Code = "C100", Name = "Customer"
        }, tenant.Owner)).Success().Value("Id");

        var draft = (await Invoices("CreateInvoice", new Wire.InvoiceInput
        {
            InvoiceType = "Sales", PartyId = customer, InvoiceDate = Date, DueDate = "2026-06-30", CurrencyCode = "PKR",
            Items = [new Wire.ItemData { ItemCode = "A", Description = "Consulting", Quantity = 2, UnitPrice = 50,
                TaxRate = 18, AccountId = sales }]
        }, tenant.Owner)).Success();
        Assert.Equal(118m, draft.Amount("TotalAmount"));
        (await Invoices("ApproveInvoice", Version(draft), tenant.Owner)).Fault("FORBIDDEN");
        var approved = (await Invoices("ApproveInvoice", Version(draft), tenant.Finance)).Success();
        var issue = Action(approved, "invoice-issue");
        var issued = (await Invoices("IssueInvoice", issue, tenant.Finance)).Success();
        Assert.Equal("Issued", issued.Value("Status"));
        Assert.Equal(issued.Value("LinkedVoucherId"), (await Invoices("IssueInvoice", issue, tenant.Finance)).Success().Value("LinkedVoucherId"));
        (await Invoices("DeleteInvoice", Version(issued), tenant.Owner)).Fault("INVALID_INVOICE_STATUS");

        var partial = new Wire.PaymentInput
        {
            InvoiceId = issued.Value("Id"), Amount = 50, PaymentDate = Day2, PaymentMethod = "Cash",
            BankOrCashAccountId = cash, ReferenceNumber = "PM-1", IdempotencyKey = "payment-1"
        };
        await SetPeriod(period, true, tenant.Owner);
        (await Payments("RecordPayment", partial, tenant.Finance)).Fault("ACCOUNTING_PERIOD_CLOSED");
        var rolledBack = (await Invoices("GetInvoiceById", Key(issued), tenant.Owner)).Success();
        Assert.Equal(0m, rolledBack.Amount("PaidAmount"));
        Assert.Equal(118m, rolledBack.Amount("OutstandingAmount"));
        await SetPeriod(period, false, tenant.Owner);
        var payment1 = (await Payments("RecordPayment", partial, tenant.Finance)).Success();
        Assert.Equal(payment1.Value("Id"), (await Payments("RecordPayment", partial, tenant.Finance)).Success().Value("Id"));
        partial.IdempotencyKey = "another-key";
        (await Payments("RecordPayment", partial, tenant.Finance)).Fault("DUPLICATE_TRANSACTION");
        var partialInvoice = (await Invoices("GetInvoiceById", Key(issued), tenant.Owner)).Success();
        Assert.Equal("PartiallyPaid", partialInvoice.Value("Status"));
        Assert.Equal(68m, partialInvoice.Amount("OutstandingAmount"));
        partial.ReferenceNumber = "PM-2";
        partial.Amount = 69;
        (await Payments("RecordPayment", partial, tenant.Finance)).Fault("PAYMENT_EXCEEDS_OUTSTANDING_AMOUNT");
        partial.Amount = 68;
        var payment2 = (await Payments("RecordPayment", partial, tenant.Finance)).Success();
        var paid = (await Invoices("GetInvoiceById", Key(issued), tenant.Owner)).Success();
        Assert.Equal("Paid", paid.Value("Status"));
        (await Invoices("CancelInvoice", Reverse(paid, Day3, "cancel"), tenant.Finance)).Fault("INVALID_INVOICE_STATUS");
        var sheet = (await Reports("GetBalanceSheet", new Wire.AsOf { Date = Day2 }, tenant.Owner)).Success();
        Assert.Equal(118m, sheet.Amount("Assets"));
        Assert.Equal(18m, sheet.Amount("Liabilities"));
        Assert.Equal(100m, sheet.Amount("CurrentAndPriorUnclosedEarnings"));
        Assert.Equal(sheet.Amount("Assets"), sheet.Amount("TotalLiabilitiesAndEquity"));

        foreach (var payment in new[] { payment1, payment2 })
            (await Payments("ReversePayment", new Wire.PaymentReversal
            {
                Id = payment.Value("Id"), Date = Day3, IdempotencyKey = payment.Value("Id")
            }, tenant.Finance)).Success();
        var reopened = (await Invoices("GetInvoiceById", Key(issued), tenant.Owner)).Success();
        Assert.Equal(118m, reopened.Amount("OutstandingAmount"));
        var lastDay = "2026-06-04";
        (await Invoices("CancelInvoice", Reverse(reopened, lastDay, "cancel"), tenant.Finance)).Success();
        Assert.Equal(0m, (await Reports("GetAccountsReceivableAging", new Wire.AsOf { Date = Day2 }, tenant.Owner)).Success()
            .Amount("TotalOutstanding"));
        Assert.Equal(118m, (await Reports("GetAccountsReceivableAging", new Wire.AsOf { Date = Day3 }, tenant.Owner)).Success()
            .Amount("TotalOutstanding"));
        var statement = (await Reports("GetCustomerStatement",
            new Wire.StatementFilter { PartyId = customer, From = Date, To = lastDay }, tenant.Owner)).Success();
        Assert.Equal(0m, statement.Amount("ClosingBalance"));
        Assert.Equal("6", statement.Elements().Single(row => row.Name.LocalName == "Lines").Value("TotalCount"));
        var income = (await Reports("GetProfitAndLoss", new Wire.DateRange { From = Date, To = lastDay }, tenant.Owner)).Success();
        Assert.Equal(0m, income.Amount("NetIncome"));
    }

    [Fact]
    public async Task Concurrent_creates_allocate_unique_numbers()
    {
        var tenant = await NewTenant();
        var cash = await NewAccount("1000", "Asset", tenant.Owner);
        var equity = await NewAccount("3000", "Equity", tenant.Owner);
        var tasks = Enumerable.Range(0, 8).Select(_ => Vouchers("CreateVoucher", Journal(cash, equity, 1, 1), tenant.Owner));
        var numbers = (await Task.WhenAll(tasks)).Select(reply => reply.Success().Value("VoucherNumber")).ToArray();
        Assert.Equal(8, numbers.Distinct().Count());
        Assert.Contains("V-JOURNAL-00000001", numbers);
        Assert.Contains("V-JOURNAL-00000008", numbers);
    }

    [Fact]
    public async Task Draft_replacements_persist_new_lines_and_drafts_can_be_deleted()
    {
        var tenant = await NewTenant();
        var cash = await NewAccount("1000", "Asset", tenant.Owner);
        var capital = await NewAccount("3000", "Equity", tenant.Owner);
        var sales = await NewAccount("4100", "Revenue", tenant.Owner);
        var voucher = (await Vouchers("CreateVoucher", Journal(cash, capital, 100, 100), tenant.Owner)).Success();
        var changedVoucher = (await Vouchers("UpdateVoucher", new Wire.VoucherChange
        {
            Id = voucher.Value("Id"), Version = voucher.Value("ConcurrencyVersion"),
            Voucher = Journal(cash, capital, 150, 150)
        }, tenant.Owner)).Success();
        Assert.Equal(150m, (await Vouchers("GetVoucherById", Key(changedVoucher), tenant.Owner)).Success().Amount("TotalDebit"));
        (await Vouchers("DeleteVoucher", Version(changedVoucher), tenant.Owner)).Success();
        (await Vouchers("GetVoucherById", Key(voucher), tenant.Owner)).Fault("RESOURCE_NOT_FOUND");

        var customer = (await soap.Send("Customer", "customers", "CreateCustomer",
            new Wire.PartyInput { Code = "C100", Name = "Customer" }, tenant.Owner)).Success();
        var input = new Wire.InvoiceInput
        {
            InvoiceType = "Sales", PartyId = customer.Value("Id"), InvoiceDate = Date, DueDate = Day3,
            Items = [new Wire.ItemData { ItemCode = "ITEM", Description = "Service", Quantity = 1, UnitPrice = 25, AccountId = sales }]
        };
        var invoice = (await Invoices("CreateInvoice", input, tenant.Owner)).Success();
        input.Items[0].UnitPrice = 40;
        var changedInvoice = (await Invoices("UpdateInvoice", new Wire.InvoiceChange
        {
            Id = invoice.Value("Id"), Version = invoice.Value("ConcurrencyVersion"), Invoice = input
        }, tenant.Owner)).Success();
        Assert.Equal(40m, (await Invoices("GetInvoiceById", Key(changedInvoice), tenant.Owner)).Success().Amount("TotalAmount"));
        (await Invoices("DeleteInvoice", Version(changedInvoice), tenant.Owner)).Success();
        (await Invoices("GetInvoiceById", Key(invoice), tenant.Owner)).Fault("RESOURCE_NOT_FOUND");
    }

    [Fact]
    public async Task Purchase_issues_input_tax_and_supplier_payment_moves_the_payables_subledger()
    {
        var tenant = await NewTenant();
        var bank = await NewAccount("1000", "Asset", tenant.Owner);
        var inputTax = await NewAccount("1300", "Asset", tenant.Owner);
        var payables = await NewAccount("2100", "Liability", tenant.Owner);
        var expense = await NewAccount("5100", "Expense", tenant.Owner);
        await NewPeriod(tenant.Owner, false);
        await Map(tenant.Owner, "Bank", bank);
        await Map(tenant.Owner, "InputTax", inputTax);
        await Map(tenant.Owner, "Payables", payables);
        var supplier = (await soap.Send("Supplier", "suppliers", "CreateSupplier",
            new Wire.PartyInput { Code = "S100", Name = "Supplier" }, tenant.Owner)).Success().Value("Id");
        var draft = (await Invoices("CreateInvoice", new Wire.InvoiceInput
        {
            InvoiceType = "Purchase", PartyId = supplier, InvoiceDate = Date, DueDate = Day3,
            Items = [new Wire.ItemData { ItemCode = "ITEM", Description = "Services", Quantity = 1, UnitPrice = 500,
                TaxRate = 18, AccountId = expense }]
        }, tenant.Owner)).Success();
        var approved = (await Invoices("ApproveInvoice", Version(draft), tenant.Finance)).Success();
        var issued = (await Invoices("IssueInvoice", Action(approved, "purchase-issue"), tenant.Finance)).Success();
        Assert.Equal(590m, issued.Amount("OutstandingAmount"));
        var payment = (await Payments("RecordPayment", new Wire.PaymentInput
        {
            InvoiceId = issued.Value("Id"), Amount = 200, PaymentDate = Day2, PaymentMethod = "BankTransfer",
            BankOrCashAccountId = bank, ReferenceNumber = "SUPPLIER-WIRE", IdempotencyKey = "pay-supplier"
        }, tenant.Finance)).Success();
        Assert.Equal("Posted", payment.Value("Status"));
        var aging = (await Reports("GetAccountsPayableAging", new Wire.AsOf { Date = Day2 }, tenant.Owner)).Success();
        Assert.Equal(390m, aging.Amount("TotalOutstanding"));
        var statement = (await Reports("GetSupplierStatement", new Wire.StatementFilter
        {
            PartyId = supplier, From = Day2, To = Day3
        }, tenant.Owner)).Success();
        Assert.Equal(590m, statement.Amount("OpeningBalance"));
        Assert.Equal(390m, statement.Amount("ClosingBalance"));
        var tax = (await Ledger("GetAccountBalance", new Wire.BalanceInput { AccountId = inputTax, From = Date, To = Day3 },
            tenant.Owner)).Success();
        Assert.Equal(90m, tax.Amount("PeriodDebit"));
        var spending = (await Reports("GetProfitAndLoss", new Wire.DateRange { From = Date, To = Day3 },
            tenant.Owner)).Success();
        Assert.Equal(500m, spending.Amount("Expenses"));
        Assert.Equal(-500m, spending.Amount("NetIncome"));
    }

    [Fact]
    public async Task Changed_membership_and_password_invalidate_existing_sessions()
    {
        var tenant = await NewTenant();
        var username = "viewer-" + Guid.NewGuid().ToString("N");
        var user = (await soap.Send("UserManagement", "users", "CreateUser", new Wire.UserInput
        {
            Username = username, Email = $"{username}@example.test", Password = soap.Password, Roles = ["Viewer"]
        }, tenant.Owner)).Success();
        var old = (await soap.Login(username, soap.Password, tenant.Org)).Success();
        (await soap.Send("UserManagement", "users", "SetUserRoles",
            new Wire.UserRolesInput { UserId = user.Value("UserId"), Roles = ["Accountant"] }, tenant.Owner)).Success();
        (await Accounts("GetAccounts", new Wire.AccountFilter(), old.Value("AccessToken"))).Fault("UNAUTHENTICATED");
        var rotated = (await soap.Send("Auth", "auth", "RefreshToken",
            new Wire.RefreshInput { RefreshToken = old.Value("RefreshToken") })).Success();
        var newPassword = Guid.NewGuid().ToString("N") + "aA8!";
        (await soap.Send("Auth", "auth", "ChangePassword", new Wire.ChangePasswordInput
        {
            CurrentPassword = soap.Password, NewPassword = newPassword
        }, rotated.Value("AccessToken"))).Success();
        (await Accounts("GetAccounts", new Wire.AccountFilter(), rotated.Value("AccessToken"))).Fault("UNAUTHENTICATED");
        (await soap.Send("Auth", "auth", "RefreshToken",
            new Wire.RefreshInput { RefreshToken = rotated.Value("RefreshToken") })).Fault("UNAUTHENTICATED");
        (await soap.Login(username, newPassword, tenant.Org)).Success();
    }

    private async Task UpdateLedger(string id)
    {
        await using var connection = new Npgsql.NpgsqlConnection(soap.Connection);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new Npgsql.NpgsqlCommand(
            "UPDATE accounting.\"LedgerEntries\" SET \"Description\" = 'tampered' WHERE \"OrganizationId\" = @id", connection);
        command.Parameters.AddWithValue("id", Guid.Parse(id));
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<(string Org, string Owner, string Finance)> NewTenant()
    {
        var bootstrap = await soap.Token("superadmin");
        var org = (await soap.Send("Organization", "organizations", "CreateOrganization",
            new Wire.OrganizationInput { Name = "Isolated test organization" }, bootstrap)).Success().Value("Id");
        var owner = await soap.Token("superadmin", org);
        var finance = "finance-" + Guid.NewGuid().ToString("N");
        (await soap.Send("UserManagement", "users", "CreateUser", new Wire.UserInput
        {
            Username = finance, Email = $"{finance}@example.test", Password = soap.Password, Roles = ["FinanceManager"]
        }, owner)).Success();
        return (org, owner, await soap.Token(finance, org));
    }

    private async Task<string> NewAccount(string code, string type, string token) =>
        (await Accounts("CreateAccount", Account(code, type), token)).Success().Value("Id");

    private async Task<XElement> NewPeriod(string owner, bool closed) =>
        (await soap.Send("AccountingPeriod", "periods", "CreateAccountingPeriod",
            new Wire.PeriodInput { Name = "FY 2026", StartDate = "2026-01-01", EndDate = "2026-12-31", IsClosed = closed }, owner)).Success();

    private async Task SetPeriod(XElement period, bool closed, string owner) =>
        (await soap.Send("AccountingPeriod", "periods", "UpdateAccountingPeriod", new Wire.PeriodChange
        {
            Id = period.Value("Id"), Period = new Wire.PeriodInput
            {
                Name = "FY 2026", StartDate = "2026-01-01", EndDate = "2026-12-31", IsClosed = closed
            }
        }, owner)).Success();

    private async Task Map(string owner, string type, string account) =>
        (await soap.Send("Organization", "organizations", "CreateAccountMapping",
            new Wire.MappingInput { MappingType = type, AccountId = account }, owner)).Success();

    private Task<SoapReply> Accounts(string operation, object data, string token) => soap.Send("Account", "accounts", operation, data, token);
    private Task<SoapReply> Vouchers(string operation, object data, string token) => soap.Send("Voucher", "vouchers", operation, data, token);
    private Task<SoapReply> Invoices(string operation, object data, string token) => soap.Send("Invoice", "invoices", operation, data, token);
    private Task<SoapReply> Payments(string operation, object data, string token) => soap.Send("Payment", "payments", operation, data, token);
    private Task<SoapReply> Ledger(string operation, object data, string token) => soap.Send("Ledger", "ledger", operation, data, token);
    private Task<SoapReply> Reports(string operation, object data, string token) => soap.Send("Report", "reports", operation, data, token);

    private static Wire.AccountInput Account(string code, string type, string? parent = null, bool posting = true) =>
        new() { AccountCode = code, AccountName = code, AccountType = type, ParentAccountId = parent, IsActive = true, IsPostingAccount = posting };

    private static Wire.VoucherInput Journal(string debit, string credit, decimal debitAmount, decimal creditAmount) =>
        new()
        {
            VoucherType = "Journal", VoucherDate = Date, CurrencyCode = "PKR",
            Entries = [new Wire.EntryData { AccountId = debit, DebitAmount = debitAmount },
                new Wire.EntryData { AccountId = credit, CreditAmount = creditAmount }]
        };

    private static Wire.EntityKey Key(XElement entity) => new() { Id = entity.Value("Id") };
    private static Wire.VersionKey Version(XElement entity) => new() { Id = entity.Value("Id"), Version = entity.Value("ConcurrencyVersion") };
    private static Wire.DocumentAction Action(XElement entity, string key) => new()
    {
        Id = entity.Value("Id"), Version = entity.Value("ConcurrencyVersion"), IdempotencyKey = key
    };
    private static Wire.DocumentReversal Reverse(XElement entity, string date, string key) => new()
    {
        Id = entity.Value("Id"), Version = entity.Value("ConcurrencyVersion"), Date = date, IdempotencyKey = key
    };
}
