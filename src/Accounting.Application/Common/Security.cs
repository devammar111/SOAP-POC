namespace Accounting.Application;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Accountant = "Accountant";
    public const string FinanceManager = "FinanceManager";
    public const string Auditor = "Auditor";
    public const string Viewer = "Viewer";

    private static readonly string[] Read =
    [
        "Accounts.Read", "Vouchers.Read", "Ledger.Read", "Invoices.Read", "Payments.Read", "Reports.Read",
        "AccountingPeriods.Read", "Customers.Read", "Suppliers.Read", "Settings.Read"
    ];

    private static readonly string[] Edit =
    [
        "Accounts.Create", "Accounts.Update", "Vouchers.Create", "Vouchers.Update", "Vouchers.Delete",
        "Invoices.Create", "Invoices.Update", "Invoices.Delete", "Customers.Manage", "Suppliers.Manage"
    ];

    private static readonly string[] Authorize =
    [
        "Vouchers.Approve", "Vouchers.Post", "Vouchers.Reverse", "Invoices.Approve", "Invoices.Issue",
        "Invoices.Cancel", "Payments.Create", "Payments.Reverse", "Reports.Export"
    ];

    private static readonly string[] Manage =
    [
        "Users.Read", "Users.Manage", "Organizations.Manage", "AccountingPeriods.Manage", "Accounts.Delete"
    ];

    private static readonly Dictionary<string, string[]> Matrix = new(StringComparer.Ordinal)
    {
        [SuperAdmin] = [..Read, ..Edit, ..Authorize, ..Manage, "Organizations.Create"],
        [Admin] = [..Read, ..Edit, ..Authorize, ..Manage],
        [Accountant] = [..Read, ..Edit, "Payments.Create"],
        [FinanceManager] = [..Read, ..Authorize, "AccountingPeriods.Manage"],
        [Auditor] = [..Read, "Reports.Export"],
        [Viewer] = Read
    };

    public static IEnumerable<string> Names => Matrix.Keys;
    public static IEnumerable<string> AllPermissions => Matrix.Values.SelectMany(values => values).Distinct();

    public static string[] PermissionsFor(IEnumerable<string> roles) => roles
        .Where(Matrix.ContainsKey).SelectMany(role => Matrix[role]).Distinct().Order().ToArray();
}
