using Accounting.Application;
using Accounting.Domain;
using Accounting.Infrastructure.Identity;
using Accounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Accounting.SoapApi;

internal static class OwnerProvisioning
{
    public static async Task Run(IServiceProvider services, IConfiguration configuration)
    {
        var section = configuration.GetRequiredSection("ProvisionOwner");
        var name = Rules.Text(section["OrganizationName"], 160, true);
        var username = Rules.Text(section["Username"], 100, true);
        var email = Rules.Text(section["Email"], 254, true);
        var password = section["Password"] ?? throw new InvalidOperationException("Set ProvisionOwner__Password.");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtextextended('accounting-owner-provisioning', 0))");
        var user = new AppUser { Id = Guid.NewGuid(), UserName = username, Email = email, LockoutEnabled = true };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Owner provisioning failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        var organization = new Organization(Guid.NewGuid(), name);
        db.Add(organization);
        db.Add(new AccountingSettings(organization.Id, "PKR"));
        db.Add(new OrganizationMembership(organization.Id, user.Id, Roles.SuperAdmin));
        db.Add(new AuditLog(organization.Id, user.Id, nameof(OrganizationMembership), user.Id,
            "ProvisionOwner", "null", "[\"SuperAdmin\"]", DateTime.UtcNow, Guid.NewGuid().ToString("N")));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"Provisioned organization {organization.Id:D} for {username}.");
    }
}
