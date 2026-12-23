using System.Threading.RateLimiting;
using Accounting.Application;
using Accounting.Infrastructure.Persistence;
using Accounting.SoapApi.Security;
using Accounting.SoapApi.Services;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Elastic.Ingest.Elasticsearch;
using Elastic.Serilog.Sinks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace Accounting.SoapApi;

public static class AccountingHost
{
    public static async Task<WebApplication> Build(WebApplicationBuilder builder)
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
        jwt.Validate();
        var connection = builder.Configuration.GetConnectionString("Accounting")
            ?? throw new InvalidOperationException("Configure ConnectionStrings__Accounting.");
        var development = builder.Environment.IsDevelopment();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = ServiceRegistry.MaxMessageSize;
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
        });
        builder.Services.AddRequestTimeouts(options =>
            options.DefaultPolicy = new Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(30) });
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddAccountingApplication(builder.Configuration["MediatR:LicenseKey"]);
        builder.Services.AddAccountingInfrastructure(connection, jwt.RefreshDays);
        builder.Services.AddAccountingSecurity(jwt);
        builder.Services.AddScoped<SoapDispatcher>();
        ServiceRegistry.RegisterImplementations(builder.Services);
        builder.Services.AddServiceModelServices().AddServiceModelMetadata();
        builder.Services.AddSingleton<IServiceBehavior, SoapDispatchBehavior>();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var action = context.Request.Headers["SOAPAction"].ToString().Trim('"');
                var anonymousAuth = HttpMethods.IsPost(context.Request.Method) &&
                    context.Request.Path.Equals("/soap/v1/AuthService.svc", StringComparison.OrdinalIgnoreCase) &&
                    action is "urn:accounting:auth:v1/Login" or "urn:accounting:auth:v1/RefreshToken";
                var key = context.Connection.RemoteIpAddress?.ToString() ?? "local";
                return anonymousAuth ? RateLimitPartition.GetFixedWindowLimiter(key, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = builder.Configuration.GetValue("Security:AuthRequestsPerMinute", 30),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }) : RateLimitPartition.GetNoLimiter("unlimited");
            });
        });
        builder.Services.AddSerilog((_, log) =>
        {
            log.Enrich.FromLogContext()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Warning)
                .WriteTo.Console();
            if (builder.Configuration.GetValue("Logging:RollingFile:Enabled", true))
                log.WriteTo.File(builder.Configuration["Logging:RollingFile:Path"] ?? "logs/accounting-.log",
                    rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, rollOnFileSizeLimit: true,
                    fileSizeLimitBytes: 50 * 1024 * 1024);
            if (Uri.TryCreate(builder.Configuration["Elastic:Endpoint"], UriKind.Absolute, out var elastic))
                log.WriteTo.Elasticsearch([elastic], options =>
                {
                    options.DataStream = new("logs", "accounting", development ? "development" : "production");
                    options.BootstrapMethod = BootstrapMethod.None;
                }, transport =>
                {
                    var apiKey = builder.Configuration["Elastic:ApiKey"];
                    if (!string.IsNullOrWhiteSpace(apiKey))
                        transport.Authentication(new Elastic.Transport.ApiKey(apiKey));
                });
        });
        var openTelemetry = builder.Services.AddOpenTelemetry().ConfigureResource(resource => resource.AddService("Accounting.SoapApi"));
        openTelemetry.WithTracing(tracing =>
        {
            tracing.AddAspNetCoreInstrumentation().AddSource(AccountingTelemetry.Name);
            if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null) tracing.AddOtlpExporter();
        });
        openTelemetry.WithMetrics(metrics =>
        {
            metrics.AddAspNetCoreInstrumentation().AddMeter(AccountingTelemetry.Name);
            if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null) metrics.AddOtlpExporter();
        });
        builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgresql", tags: ["ready"]);
        var app = builder.Build();
        if (development && builder.Configuration.GetValue<bool>("Database:Migrate"))
        {
            using var scope = app.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AccountingDbContext>().Database.MigrateAsync();
        }
        if (development && builder.Configuration.GetValue<bool>("Seed:Enabled"))
            await DevelopmentSeed.Run(app.Services, app.Configuration, app.Lifetime.ApplicationStopping);
        app.UseRequestTimeouts();
        app.UseRateLimiter();
        app.Use(async (context, next) =>
        {
            if (!development && !context.Request.IsHttps && context.Request.Path.StartsWithSegments("/soap"))
            {
                context.Response.StatusCode = StatusCodes.Status426UpgradeRequired;
                return;
            }
            if (context.Request.Path.StartsWithSegments("/soap") && context.Request.Headers.ContainsKey("Authorization"))
            {
                var authentication = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
                if (authentication.Succeeded && authentication.Principal is { } principal)
                    context.User = principal;
            }

            var provided = context.Request.Headers["X-Correlation-ID"].ToString();
            var correlation = provided.Length is > 0 and <= 64 &&
                provided.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
                ? provided : Guid.NewGuid().ToString("N");
            context.Response.Headers["X-Correlation-ID"] = correlation;
            context.RequestServices.GetRequiredService<CallerSession>()
                .Bind(context.User.Identity?.IsAuthenticated == true ? context.Items[typeof(OperationIdentity)] as OperationIdentity : null, correlation);
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlation))
                await next();
        });
        app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostic, context) =>
        {
            var caller = context.RequestServices.GetRequiredService<CallerSession>();
            diagnostic.Set("UserId", caller.Identity?.UserId);
            diagnostic.Set("OrganizationId", caller.Identity?.OrganizationId);
        });
        app.UseServiceModel(services => ServiceRegistry.RegisterServices(services, tls: !development));
        if (development)
        {
            var metadata = app.Services.GetRequiredService<ServiceMetadataBehavior>();
            metadata.HttpGetEnabled = true;
            metadata.HttpsGetEnabled = true;
        }
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

        return app;
    }
}
