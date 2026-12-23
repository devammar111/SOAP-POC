using Accounting.SoapApi;

var provision = args.Contains("--provision-owner", StringComparer.Ordinal);
var hostArgs = args.Where(argument => argument != "--provision-owner").ToArray();
await using var app = await AccountingHost.Build(WebApplication.CreateBuilder(hostArgs));
if (provision)
{
    await OwnerProvisioning.Run(app.Services, app.Configuration);
    return;
}
await app.RunAsync();
