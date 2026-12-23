using Accounting.Application;
using Accounting.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Infrastructure.Persistence;

public static class Registration
{
    public static IServiceCollection AddAccountingInfrastructure(this IServiceCollection services, string connectionString, int refreshDays)
    {
        services.AddDbContext<AccountingDbContext>(options => Configure(options, connectionString));
        services.AddIdentityCore<AppUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AccountingDbContext>();
        services.AddSingleton(new IdentityOptionsForAccounting(refreshDays));
        services.AddScoped<IAccountingStore, AccountingStore>();
        services.AddScoped<MembershipDirectory>();
        services.AddScoped<IdentityOperations>();
        services.AddScoped<IIdentityOperations>(provider => provider.GetRequiredService<IdentityOperations>());
        services.AddScoped<IOrganizationDirectory>(provider => provider.GetRequiredService<IdentityOperations>());
        return services;
    }

    internal static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "accounting"));
}

public sealed class AccountingDesignFactory : IDesignTimeDbContextFactory<AccountingDbContext>
{
    public AccountingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AccountingDbContext>();
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Accounting")
            ?? "Host=localhost;Database=accounting";
        Registration.Configure(options, connection);
        return new AccountingDbContext(options.Options, new CallerSession());
    }
}
