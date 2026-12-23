using Accounting.Application;
using Accounting.Domain;
using Accounting.Infrastructure.Identity;
using Accounting.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

internal static class DevelopmentSeed
{
    public static readonly Guid OrganizationId = Guid.Parse("11111111-1111-4111-8111-111111111111");

    public static async Task Run(IServiceProvider services, IConfiguration configuration, CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AccountingDbContext>();
        var users = provider.GetRequiredService<UserManager<AppUser>>();
        var actors = new Dictionary<string, Guid>();
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({OrganizationId.ToString("D")}, 0))", ct);
            var org = await db.Set<Organization>().IgnoreQueryFilters(["OrganizationIsolation"])
                .SingleOrDefaultAsync(row => row.Id == OrganizationId, ct);
            if (org is null)
            {
                db.Add(new Organization(OrganizationId, "Demo Accounting"));
                db.Add(new AccountingSettings(OrganizationId, "PKR"));
                await db.SaveChangesAsync(ct);
            }

            foreach (var role in Roles.Names)
            {
                var username = role.ToLowerInvariant();
                var user = await users.FindByNameAsync(username);
                if (user is null)
                {
                    var password = configuration[$"Seed:Passwords:{role}"] ?? configuration["Seed:Password"]
                        ?? throw new InvalidOperationException($"Provide a development password for {role} via configuration.");
                    user = new AppUser { Id = Guid.NewGuid(), UserName = username, Email = $"{username}@example.test", LockoutEnabled = true };
                    var result = await users.CreateAsync(user, password);
                    if (!result.Succeeded)
                        throw new InvalidOperationException($"Seed user {username} could not be created: {string.Join(", ", result.Errors.Select(error => error.Code))}");
                }
                var assigned = await db.Set<OrganizationMembership>()
                    .AnyAsync(row => row.OrganizationId == OrganizationId && row.UserId == user.Id && row.Role == role, ct);
                if (!assigned) db.Add(new OrganizationMembership(OrganizationId, user.Id, role));
                actors.Add(role, user.Id);
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        using var adminScope = ForRole(services, actors, Roles.SuperAdmin);
        using var accountantScope = ForRole(services, actors, Roles.Accountant);
        using var financeScope = ForRole(services, actors, Roles.FinanceManager);
        var admin = adminScope.ServiceProvider.GetRequiredService<ISender>();
        var clerk = accountantScope.ServiceProvider.GetRequiredService<ISender>();
        var manager = financeScope.ServiceProvider.GetRequiredService<ISender>();
        var tenantDb = adminScope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var periods = await admin.Send(new GetAccountingPeriods(new(1, 200, null)), ct);
        foreach (var year in Enumerable.Range(today.Year - 1, 3))
        {
            var start = new DateOnly(year, 1, 1);
            var end = new DateOnly(year, 12, 31);
            if (!periods.Items.Any(row => row.StartDate <= end && row.EndDate >= start))
                await admin.Send(new CreateAccountingPeriod(new($"FY {year}", start, end, false)), ct);
        }

        (string Code, string Name, AccountType Type, string? Parent)[] chart =
        [
            ("1000", "Assets", AccountType.Asset, null), ("1010", "Cash", AccountType.Asset, "1000"),
            ("1020", "Bank", AccountType.Asset, "1000"), ("1100", "Accounts Receivable", AccountType.Asset, "1000"),
            ("1200", "Inventory", AccountType.Asset, "1000"), ("1300", "Recoverable Input Tax", AccountType.Asset, "1000"),
            ("2000", "Liabilities", AccountType.Liability, null), ("2100", "Accounts Payable", AccountType.Liability, "2000"),
            ("2200", "Output Tax Payable", AccountType.Liability, "2000"),
            ("3000", "Equity", AccountType.Equity, null), ("3100", "Owner Capital", AccountType.Equity, "3000"),
            ("4000", "Revenue", AccountType.Revenue, null), ("4100", "Sales Revenue", AccountType.Revenue, "4000"),
            ("5000", "Expenses", AccountType.Expense, null), ("5100", "Operating Expense", AccountType.Expense, "5000")
        ];
        var ids = new Dictionary<string, Guid>();
        var existing = (await admin.Send(new GetAccounts(new(1, 200, null, null, false, null, null, null)), ct)).Items
            .ToDictionary(account => account.AccountCode);
        foreach (var (code, name, type, parent) in chart)
        {
            if (!existing.TryGetValue(code, out var account))
                account = await admin.Send(new CreateAccount(new(code, name, type, parent is null ? null : ids[parent],
                    "", parent is not null, true)), ct);
            ids[code] = account.Id;
        }

        var mappings = await admin.Send(new GetAccountMappings(new()), ct);
        (MappingType Type, string Code)[] defaults =
        [
            (MappingType.Receivables, "1100"), (MappingType.Payables, "2100"),
            (MappingType.OutputTax, "2200"), (MappingType.InputTax, "1300"), (MappingType.Cash, "1010"), (MappingType.Bank, "1020")
        ];
        foreach (var (type, code) in defaults)
            if (!mappings.Any(mapping => mapping.MappingType == type)) await admin.Send(new CreateAccountMapping(new(type, ids[code])), ct);

        var customer = (await admin.Send(new GetCustomers(new(1, 50, "DEMO-C")), ct)).Items.FirstOrDefault(row => row.Code == "DEMO-C")
            ?? await admin.Send(new CreateCustomer(new("DEMO-C", "Demo Customer", null)), ct);
        var supplier = (await admin.Send(new GetSuppliers(new(1, 50, "DEMO-S")), ct)).Items.FirstOrDefault(row => row.Code == "DEMO-S")
            ?? await admin.Send(new CreateSupplier(new("DEMO-S", "Demo Supplier", null)), ct);
        if (!configuration.GetValue("Seed:FinancialData", true)) return;

        var reference = "DEMO-OPENING";
        var openingId = await tenantDb.Set<Voucher>().Where(row => row.ReferenceNumber == reference)
            .Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct);
        var opening = openingId is { } id ? await clerk.Send(new GetVoucherById(new(id)), ct)
            : await clerk.Send(new CreateVoucher(new(VoucherType.Journal, today, "PKR", reference, "Opening capital",
                [new(ids["1010"], 10_000, 0, null, null), new(ids["3100"], 0, 10_000, null, null)])), ct);
        if (opening.Status == VoucherStatus.Draft)
            opening = await clerk.Send(new SubmitVoucherForApproval(new(opening.Id, opening.ConcurrencyVersion)), ct);
        if (opening.Status == VoucherStatus.PendingApproval)
            opening = await manager.Send(new ApproveVoucher(new(opening.Id, opening.ConcurrencyVersion)), ct);
        if (opening.Status == VoucherStatus.Approved)
            await manager.Send(new PostVoucher(new(opening.Id, opening.ConcurrencyVersion, reference)), ct);

        var sales = await SeedInvoice(InvoiceType.Sales, customer.Id, ids["4100"], "DEMO-SALE", 1_000);
        await SeedInvoice(InvoiceType.Purchase, supplier.Id, ids["5100"], "DEMO-PURCHASE", 500);
        if (!await tenantDb.Set<Payment>().AnyAsync(row => row.ReferenceNumber == "DEMO-RECEIPT", ct))
            await manager.Send(new RecordPayment(new(sales.Id, today, 500, PaymentMethod.Cash, "DEMO-RECEIPT",
                ids["1010"], "DEMO-RECEIPT")), ct);

        async Task<InvoiceView> SeedInvoice(InvoiceType type, Guid partyId, Guid accountId, string external, decimal unitPrice)
        {
            var existingId = await tenantDb.Set<Invoice>().Where(row => row.ReferenceNumber == external)
                .Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct);
            var invoice = existingId is { } found ? await clerk.Send(new GetInvoiceById(new(found)), ct)
                : await clerk.Send(new CreateInvoice(new(type, partyId, today, today.AddDays(30), "PKR", external,
                    "Development demonstration", [new("DEMO", "Services", 1, unitPrice, 0, 18, accountId)])), ct);
            if (invoice.Status == InvoiceStatus.Draft)
                invoice = await manager.Send(new ApproveInvoice(new(invoice.Id, invoice.ConcurrencyVersion)), ct);
            return invoice.Status == InvoiceStatus.Approved
                ? await manager.Send(new IssueInvoice(new(invoice.Id, invoice.ConcurrencyVersion, external)), ct)
                : invoice;
        }
    }

    private static IServiceScope ForRole(IServiceProvider services, Dictionary<string, Guid> users, string role)
    {
        var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CallerSession>().Bind(
            new(users[role], OrganizationId, role.ToLowerInvariant(), [role], Roles.PermissionsFor([role])),
            $"seed-{Guid.NewGuid():N}");
        return scope;
    }
}
