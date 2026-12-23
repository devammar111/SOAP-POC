using System.Net;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Text;
using System.Xml.Linq;
using Accounting.SoapApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;
using Wire = Accounting.SoapApi.Contracts;

namespace Accounting.IntegrationTests;

public sealed class SoapFixture : IAsyncLifetime
{
    public const string SeedOrg = "11111111-1111-4111-8111-111111111111";
    public static readonly XNamespace Envelope = "http://schemas.xmlsoap.org/soap/envelope/";
    public static readonly XNamespace FaultNamespace = "urn:accounting:faults:v1";
    public string SigningKey { get; } = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    public string Password { get; } = Guid.NewGuid().ToString("N") + "aA8!";
    public HttpClient Client { get; private set; } = null!;
    public string Connection { get; private set; } = "";
    private WebApplication? _app;
    private PostgreSqlContainer? _postgres;
    private string? _adminConnection;
    private string? _verificationDatabase;

    public async ValueTask InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("ACCOUNTING_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(external))
        {
            _postgres = new PostgreSqlBuilder("postgres:17-alpine").WithPassword(Password).Build();
            await _postgres.StartAsync(TestContext.Current.CancellationToken);
            Connection = _postgres.GetConnectionString();
        }
        else
        {
            _adminConnection = external;
            _verificationDatabase = $"accounting_it_{Guid.NewGuid():N}";
            await RunSql($"CREATE DATABASE \"{_verificationDatabase}\"");
            Connection = new NpgsqlConnectionStringBuilder(external) { Database = _verificationDatabase }.ConnectionString;
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(AccountingHost).Assembly.GetName().Name,
            EnvironmentName = "Development"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Accounting"] = Connection,
            ["Jwt:SigningKey"] = SigningKey,
            ["Seed:Enabled"] = "true",
            ["Seed:Password"] = Password,
            ["Seed:FinancialData"] = "false",
            ["Database:Migrate"] = "true",
            ["Logging:RollingFile:Enabled"] = "false",
            ["Security:AuthRequestsPerMinute"] = "500"
        });
        _app = await AccountingHost.Build(builder);
        await _app.StartAsync(TestContext.Current.CancellationToken);
        Client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()), Timeout = TimeSpan.FromSeconds(40) };
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        if (_postgres is not null) await _postgres.DisposeAsync();
        if (_verificationDatabase is not null)
            await RunSql($"DROP DATABASE \"{_verificationDatabase}\" WITH (FORCE)");
    }

    public async Task<SoapReply> Send(string service, string ns, string operation, object data, string? token = null)
    {
        XNamespace contract = $"urn:accounting:{ns}:v1";
        var wire = new XElement("dto");
        using (var writer = wire.CreateWriter()) new DataContractSerializer(data.GetType()).WriteObject(writer, data);
        var payload = new XElement(Envelope + "Envelope", new XElement(Envelope + "Body",
            new XElement(contract + operation, new XElement(contract + "request", wire.Elements().Single().Elements()))));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/soap/v1/{service}Service.svc")
        {
            Content = new StringContent(payload.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml")
        };
        request.Headers.Add("SOAPAction", $"\"{contract}/{operation}\"");
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new(response.StatusCode, body);
    }

    public async Task<string> Token(string user, string org = SeedOrg) =>
        (await Login(user, Password, org)).Success().Value("AccessToken");

    public Task<SoapReply> Login(string user, string password, string org = SeedOrg) =>
        Send("Auth", "auth", "Login", new Wire.LoginInput { UsernameOrEmail = user, Password = password, OrganizationId = org });

    public async Task RunSql(string command)
    {
        await using var connection = new NpgsqlConnection(_adminConnection ?? Connection);
        await connection.OpenAsync();
        await using var sql = new NpgsqlCommand(command, connection);
        await sql.ExecuteNonQueryAsync();
    }
}

public sealed record SoapReply(HttpStatusCode Status, string Xml)
{
    public XElement Success()
    {
        Assert.True(Status == HttpStatusCode.OK, Xml);
        return XDocument.Parse(Xml).Root!.Element(SoapFixture.Envelope + "Body")!.Elements().Single().Elements().Single();
    }

    public XElement Fault(string code)
    {
        Assert.Equal(HttpStatusCode.InternalServerError, Status);
        var fault = XDocument.Parse(Xml).Root!.Element(SoapFixture.Envelope + "Body")!.Elements().Single();
        Assert.Equal(SoapFixture.Envelope + "Fault", fault.Name);
        var detail = Assert.Single(fault.Descendants(SoapFixture.FaultNamespace + "AccountingFault"));
        Assert.Equal(code, detail.Value("ErrorCode"));
        Assert.NotEmpty(detail.Value("CorrelationId"));
        return detail;
    }
}

internal static class XmlResults
{
    public static string Value(this XElement element, string name) =>
        Assert.Single(element.Elements(), child => child.Name.LocalName == name).Value;

    public static decimal Amount(this XElement element, string name) =>
        decimal.Parse(element.Value(name), System.Globalization.CultureInfo.InvariantCulture);
}
