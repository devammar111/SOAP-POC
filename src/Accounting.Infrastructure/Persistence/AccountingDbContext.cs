using Accounting.Application;
using Accounting.Domain;
using Accounting.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Infrastructure.Persistence;

public sealed class AccountingDbContext(DbContextOptions<AccountingDbContext> options, CallerSession caller)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public Guid TenantId => caller.Identity?.OrganizationId ?? Guid.Empty;

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.HasDefaultSchema("accounting");

        model.Entity<AppUser>().ToTable("Users", "identity");
        model.Entity<IdentityRole<Guid>>().ToTable("Roles", "identity");
        model.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", "identity");
        model.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", "identity");
        model.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", "identity");
        model.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", "identity");
        model.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", "identity");
        model.Entity<AppUser>().HasIndex(row => row.NormalizedEmail).IsUnique();

        var organizations = model.Entity<Organization>();
        organizations.ToTable("Organizations");
        organizations.Property(row => row.Name).HasMaxLength(160);
        organizations.HasQueryFilter("OrganizationIsolation", row => row.Id == TenantId);
        organizations.HasQueryFilter("SoftDeletion", row => !row.IsDeleted);

        var members = model.Entity<OrganizationMembership>();
        members.ToTable("OrganizationMemberships", "identity");
        members.HasKey(row => new { row.OrganizationId, row.UserId, row.Role });
        members.Property(row => row.Role).HasMaxLength(50);
        members.HasOne<Organization>().WithMany().HasForeignKey(row => row.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        members.HasOne<AppUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Restrict);

        var tokens = model.Entity<RefreshTokenRecord>();
        tokens.ToTable("RefreshTokens", "identity");
        tokens.HasKey(row => row.Hash);
        tokens.Property(row => row.Hash).HasMaxLength(64);
        tokens.Property(row => row.RevokedAt).IsConcurrencyToken();
        tokens.HasIndex(row => new { row.UserId, row.OrganizationId });
        tokens.HasOne<Organization>().WithMany().HasForeignKey(row => row.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        tokens.HasOne<AppUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Restrict);

        ConfigureMasterData(model);
        ConfigureVouchers(model);
        ConfigureInvoices(model);

        var audit = Tenant<AuditLog>(model, "AuditLogs", "audit");
        audit.Property(row => row.EntityName).HasMaxLength(100);
        audit.Property(row => row.Operation).HasMaxLength(100);
        audit.Property(row => row.CorrelationId).HasMaxLength(64);
        audit.Property(row => row.PreviousValues).HasColumnType("jsonb");
        audit.Property(row => row.NewValues).HasColumnType("jsonb");
        audit.HasIndex(row => new { row.OrganizationId, row.Timestamp });

        var idempotency = Tenant<IdempotencyRecord>(model, "IdempotencyRecords");
        idempotency.HasKey(row => new { row.OrganizationId, row.Operation, row.Key });
        idempotency.Property(row => row.Operation).HasMaxLength(100);
        idempotency.Property(row => row.Key).HasMaxLength(100);
        idempotency.Property(row => row.Fingerprint).HasMaxLength(64);

        var sequence = Tenant<DocumentSequence>(model, "DocumentSequences");
        sequence.HasKey(row => new { row.OrganizationId, row.DocumentType });
        sequence.Property(row => row.DocumentType).HasMaxLength(40);

        foreach (var property in model.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties())
            .Where(property => property.ClrType == typeof(decimal)))
        {
            property.SetPrecision(19);
            property.SetScale(4);
        }
    }

    private void ConfigureMasterData(ModelBuilder model)
    {
        var accounts = Tenant<Account>(model, "Accounts");
        accounts.HasAlternateKey(row => new { row.OrganizationId, row.Id });
        accounts.HasIndex(row => new { row.OrganizationId, row.AccountCode }).IsUnique();
        accounts.Property(row => row.AccountCode).HasMaxLength(32);
        accounts.Property(row => row.AccountName).HasMaxLength(160);
        accounts.Property(row => row.Description).HasMaxLength(1000);
        accounts.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.ParentAccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);

        ConfigureParty<Customer>(model, "Customers");
        ConfigureParty<Supplier>(model, "Suppliers");

        var periods = Tenant<AccountingPeriod>(model, "AccountingPeriods");
        periods.ToTable("AccountingPeriods", table => table.HasCheckConstraint("CK_Period_Dates", "\"StartDate\" <= \"EndDate\""));
        periods.Property(row => row.Name).HasMaxLength(100);
        periods.HasIndex(row => new { row.OrganizationId, row.StartDate, row.EndDate });

        var settings = Tenant<AccountingSettings>(model, "AccountingSettings");
        settings.HasKey(row => row.OrganizationId);
        settings.Property(row => row.BaseCurrency).HasMaxLength(3);
        var mappings = Tenant<AccountMapping>(model, "AccountMappings");
        mappings.HasKey(row => new { row.OrganizationId, row.MappingType });
        mappings.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.AccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    private void ConfigureVouchers(ModelBuilder model)
    {
        var vouchers = Tenant<Voucher>(model, "Vouchers");
        vouchers.HasAlternateKey(row => new { row.OrganizationId, row.Id });
        vouchers.HasIndex(row => new { row.OrganizationId, row.VoucherNumber }).IsUnique();
        vouchers.HasIndex(row => new { row.OrganizationId, row.VoucherDate, row.Id });
        vouchers.HasIndex(row => new { row.OrganizationId, row.ReversalOfVoucherId }).IsUnique();
        vouchers.Property(row => row.ConcurrencyVersion).IsConcurrencyToken();
        vouchers.Property(row => row.VoucherNumber).HasMaxLength(64);
        vouchers.Property(row => row.ReferenceNumber).HasMaxLength(100);
        vouchers.Property(row => row.Description).HasMaxLength(1000);
        vouchers.Property(row => row.CurrencyCode).HasMaxLength(3);
        vouchers.ToTable("Vouchers", table => table.HasCheckConstraint("CK_Voucher_Totals",
            "\"TotalDebit\" >= 0 AND \"TotalCredit\" >= 0 AND (\"Status\" NOT IN (1,2,3,5) OR (\"TotalDebit\" > 0 AND \"TotalDebit\" = \"TotalCredit\"))"));
        vouchers.HasOne<Voucher>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.ReversalOfVoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);

        var lines = Tenant<VoucherEntry>(model, "VoucherEntries");
        lines.HasAlternateKey(row => new { row.OrganizationId, row.VoucherId, row.AccountId, row.Id });
        lines.ToTable("VoucherEntries", table => table.HasCheckConstraint("CK_VoucherEntry_Amount", EntryAmount));
        lines.Property(row => row.ReferenceNumber).HasMaxLength(100);
        lines.Property(row => row.Description).HasMaxLength(1000);
        vouchers.HasMany(row => row.Entries).WithOne().HasForeignKey(row => new { row.OrganizationId, row.VoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        vouchers.Navigation(row => row.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);
        lines.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.AccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);

        var ledger = Tenant<LedgerEntry>(model, "LedgerEntries");
        ledger.ToTable("LedgerEntries", table => table.HasCheckConstraint("CK_Ledger_Amount", EntryAmount));
        ledger.HasIndex(row => new { row.OrganizationId, row.VoucherEntryId }).IsUnique();
        ledger.HasIndex(row => new { row.OrganizationId, row.TransactionDate, row.Id });
        ledger.HasIndex(row => new { row.OrganizationId, row.AccountId, row.TransactionDate, row.Id });
        ledger.Property(row => row.ReferenceNumber).HasMaxLength(100);
        ledger.Property(row => row.Description).HasMaxLength(1000);
        ledger.Property(row => row.CurrencyCode).HasMaxLength(3);
        ledger.HasOne<VoucherEntry>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.VoucherId, row.AccountId, row.VoucherEntryId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.VoucherId, row.AccountId, row.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    private void ConfigureInvoices(ModelBuilder model)
    {
        var invoices = Tenant<Invoice>(model, "Invoices");
        invoices.HasAlternateKey(row => new { row.OrganizationId, row.Id });
        invoices.HasIndex(row => new { row.OrganizationId, row.InvoiceNumber }).IsUnique();
        invoices.HasIndex(row => new { row.OrganizationId, row.LinkedVoucherId }).IsUnique();
        invoices.HasIndex(row => new { row.OrganizationId, row.CancellationVoucherId }).IsUnique();
        invoices.HasIndex(row => new { row.OrganizationId, row.InvoiceDate, row.Id });
        invoices.Property(row => row.ConcurrencyVersion).IsConcurrencyToken();
        invoices.Property(row => row.InvoiceNumber).HasMaxLength(64);
        invoices.Property(row => row.ReferenceNumber).HasMaxLength(100);
        invoices.Property(row => row.Notes).HasMaxLength(1000);
        invoices.Property(row => row.CurrencyCode).HasMaxLength(3);
        invoices.ToTable("Invoices", table =>
        {
            table.HasCheckConstraint("CK_Invoice_Amounts",
                "\"SubTotal\" >= \"DiscountAmount\" AND \"DiscountAmount\" >= 0 AND \"TaxAmount\" >= 0 AND \"TotalAmount\" > 0 AND \"TotalAmount\" = \"SubTotal\" - \"DiscountAmount\" + \"TaxAmount\" AND \"PaidAmount\" >= 0 AND \"OutstandingAmount\" >= 0 AND ((\"Status\" = 5 AND \"PaidAmount\" = 0 AND \"OutstandingAmount\" = 0) OR (\"Status\" <> 5 AND \"PaidAmount\" + \"OutstandingAmount\" = \"TotalAmount\"))");
            table.HasCheckConstraint("CK_Invoice_Party", "(\"InvoiceType\" = 1 AND \"CustomerId\" IS NOT NULL AND \"SupplierId\" IS NULL) OR (\"InvoiceType\" = 2 AND \"SupplierId\" IS NOT NULL AND \"CustomerId\" IS NULL)");
            table.HasCheckConstraint("CK_Invoice_Dates", "\"DueDate\" >= \"InvoiceDate\"");
        });
        invoices.HasOne<Customer>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.CustomerId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        invoices.HasOne<Supplier>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.SupplierId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        invoices.HasOne<Voucher>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.LinkedVoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        invoices.HasOne<Voucher>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.CancellationVoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        invoices.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.SettlementAccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);

        var items = Tenant<InvoiceItem>(model, "InvoiceItems");
        items.ToTable("InvoiceItems", table => table.HasCheckConstraint("CK_InvoiceItem_Amounts",
            "\"Quantity\" > 0 AND \"UnitPrice\" >= 0 AND \"GrossAmount\" >= \"DiscountAmount\" AND \"DiscountAmount\" >= 0 AND \"TaxRate\" BETWEEN 0 AND 100 AND \"TaxAmount\" >= 0 AND \"LineTotal\" = \"GrossAmount\" - \"DiscountAmount\" + \"TaxAmount\""));
        items.Property(row => row.ItemCode).HasMaxLength(64);
        items.Property(row => row.Description).HasMaxLength(1000);
        invoices.HasMany(row => row.Items).WithOne().HasForeignKey(row => new { row.OrganizationId, row.InvoiceId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        invoices.Navigation(row => row.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        items.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.AccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);

        var payments = Tenant<Payment>(model, "Payments");
        payments.ToTable("Payments", table => table.HasCheckConstraint("CK_Payment_Amount", "\"Amount\" > 0"));
        payments.HasIndex(row => new { row.OrganizationId, row.PaymentNumber }).IsUnique();
        payments.HasIndex(row => new { row.OrganizationId, row.ReferenceNumber }).IsUnique();
        payments.HasIndex(row => new { row.OrganizationId, row.VoucherId }).IsUnique();
        payments.HasIndex(row => new { row.OrganizationId, row.ReversalVoucherId }).IsUnique();
        payments.HasIndex(row => new { row.OrganizationId, row.PaymentDate, row.Id });
        payments.Property(row => row.PaymentNumber).HasMaxLength(64);
        payments.Property(row => row.ReferenceNumber).HasMaxLength(100);
        payments.HasOne<Invoice>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.InvoiceId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        payments.HasOne<Account>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.BankOrCashAccountId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        payments.HasOne<Voucher>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.VoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        payments.HasOne<Voucher>().WithMany().HasForeignKey(row => new { row.OrganizationId, row.ReversalVoucherId })
            .HasPrincipalKey(row => new { row.OrganizationId, row.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    private void ConfigureParty<T>(ModelBuilder model, string table) where T : Counterparty
    {
        var party = Tenant<T>(model, table);
        party.HasAlternateKey(row => new { row.OrganizationId, row.Id });
        party.HasIndex(row => new { row.OrganizationId, row.Code }).IsUnique();
        party.Property(row => row.Code).HasMaxLength(32);
        party.Property(row => row.Name).HasMaxLength(160);
        party.Property(row => row.Email).HasMaxLength(254);
    }

    private Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> Tenant<T>(ModelBuilder model,
        string table, string schema = "accounting") where T : class, ITenantRecord
    {
        var entity = model.Entity<T>();
        entity.HasBaseType((Type?)null);
        entity.ToTable(table, schema);
        entity.HasQueryFilter("OrganizationIsolation", row => EF.Property<Guid>(row, nameof(ITenantRecord.OrganizationId)) == TenantId);
        if (typeof(ISoftDeleted).IsAssignableFrom(typeof(T)))
            entity.HasQueryFilter("SoftDeletion", row => !EF.Property<bool>(row, nameof(ISoftDeleted.IsDeleted)));
        entity.HasOne<Organization>().WithMany().HasForeignKey(nameof(ITenantRecord.OrganizationId)).OnDelete(DeleteBehavior.Restrict);
        return entity;
    }

    private const string EntryAmount = "(\"DebitAmount\" > 0 AND \"CreditAmount\" = 0) OR (\"CreditAmount\" > 0 AND \"DebitAmount\" = 0)";
}
