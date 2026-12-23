using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Application;

public static class Registration
{
    public static IServiceCollection AddAccountingApplication(this IServiceCollection services, string? mediatorLicense)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<CallerSession>();
        services.AddScoped<AccountingWork>();
        services.AddScoped<AccountsOperations>();
        services.AddScoped<OrganizationsOperations>();
        services.AddScoped<CounterpartiesOperations>();
        services.AddScoped<PeriodsOperations>();
        services.AddScoped<VouchersOperations>();
        services.AddScoped<VoucherPosting>();
        services.AddScoped<InvoicesOperations>();
        services.AddScoped<PaymentsOperations>();
        services.AddScoped<LedgerOperations>();
        services.AddTransient<IValidator<IOperation>, InputValidator>();
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(typeof(Registration).Assembly);
            if (!string.IsNullOrWhiteSpace(mediatorLicense)) options.LicenseKey = mediatorLicense;
            options.AddOpenBehavior(typeof(OperationsBehavior<,>));
            options.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            options.AddOpenBehavior(typeof(ValidationBehavior<,>));
            options.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        return services;
    }
}
