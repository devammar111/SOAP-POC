namespace Accounting.Domain;

public sealed class Account : AuditedRecord, ISoftDeleted
{
    private Account() { }

    public Account(Guid organizationId, Guid user, DateTime now, string code, string name,
        AccountType type, Guid? parent, string? description, bool posting, bool active)
    {
        OrganizationId = organizationId;
        CreatedBy = user;
        CreatedAt = now;
        SetDetails(code, name, type, parent, description, posting, active);
    }

    public string AccountCode { get; private set; } = "";
    public string AccountName { get; private set; } = "";
    public AccountType AccountType { get; private set; }
    public Guid? ParentAccountId { get; private set; }
    public string Description { get; private set; } = "";
    public bool IsPostingAccount { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }

    public void Update(string code, string name, AccountType type, Guid? parent, string? description,
        bool posting, bool active, Guid user, DateTime now)
    {
        SetDetails(code, name, type, parent, description, posting, active);
        Touch(user, now);
    }

    public void Delete(Guid user, DateTime now)
    {
        IsDeleted = true;
        IsActive = false;
        Touch(user, now);
    }

    private void SetDetails(string code, string name, AccountType type, Guid? parent,
        string? description, bool posting, bool active)
    {
        AccountCode = Rules.Text(code, 32, true).ToUpperInvariant();
        AccountName = Rules.Text(name, 160, true);
        AccountType = Rules.Defined(type);
        ParentAccountId = parent;
        Description = Rules.Text(description, 1000);
        IsPostingAccount = posting;
        IsActive = active;
    }
}

public sealed class Organization : ISoftDeleted, ITenantRecord
{
    private Organization() { }
    public Organization(Guid id, string name)
    {
        Id = id;
        Rename(name);
    }

    public Guid Id { get; private init; }
    Guid ITenantRecord.OrganizationId => Id;
    public string Name { get; private set; } = "";
    public bool IsDeleted { get; private set; }

    public void Rename(string name) => Name = Rules.Text(name, 160, true);
    public void Delete() => IsDeleted = true;
}

public abstract class Counterparty : AuditedRecord, ISoftDeleted
{
    protected Counterparty() { }
    protected Counterparty(Guid organizationId, Guid user, DateTime now, string code, string name, string? email)
    {
        OrganizationId = organizationId;
        CreatedBy = user;
        CreatedAt = now;
        SetDetails(code, name, email);
    }

    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public bool IsDeleted { get; private set; }

    public void Update(string code, string name, string? email, Guid user, DateTime now)
    {
        SetDetails(code, name, email);
        Touch(user, now);
    }

    public void Delete(Guid user, DateTime now)
    {
        IsDeleted = true;
        Touch(user, now);
    }

    private void SetDetails(string code, string name, string? email)
    {
        Code = Rules.Text(code, 32, true).ToUpperInvariant();
        Name = Rules.Text(name, 160, true);
        Email = Rules.Text(email, 254);
    }
}

public sealed class Customer : Counterparty
{
    private Customer() { }
    public Customer(Guid org, Guid user, DateTime now, string code, string name, string? email)
        : base(org, user, now, code, name, email) { }
}

public sealed class Supplier : Counterparty
{
    private Supplier() { }
    public Supplier(Guid org, Guid user, DateTime now, string code, string name, string? email)
        : base(org, user, now, code, name, email) { }
}

public sealed class AccountingPeriod : ITenantRecord
{
    private AccountingPeriod() { }
    public AccountingPeriod(Guid organizationId, string name, DateOnly start, DateOnly end, bool closed)
    {
        OrganizationId = organizationId;
        Update(name, start, end, closed);
    }

    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrganizationId { get; private init; }
    public string Name { get; private set; } = "";
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public bool IsClosed { get; private set; }

    public void Update(string name, DateOnly start, DateOnly end, bool closed)
    {
        Rules.Require(start != default && start <= end, "VALIDATION_ERROR", "The period date range is invalid.");
        Name = Rules.Text(name, 100, true);
        StartDate = start;
        EndDate = end;
        IsClosed = closed;
    }
}

public sealed class AccountingSettings : ITenantRecord
{
    private AccountingSettings() { }
    public AccountingSettings(Guid organizationId, string currency)
    {
        OrganizationId = organizationId;
        Update(currency);
    }

    public Guid OrganizationId { get; private init; }
    public string BaseCurrency { get; private set; } = "PKR";

    public void Update(string currency)
    {
        var value = Rules.Text(currency, 3, true).ToUpperInvariant();
        Rules.Require(value == "PKR", "VALIDATION_ERROR", "This installation supports PKR only.");
        BaseCurrency = value;
    }
}

public sealed class AccountMapping : ITenantRecord
{
    private AccountMapping() { }
    public AccountMapping(Guid organizationId, MappingType type, Guid accountId)
    {
        OrganizationId = organizationId;
        MappingType = Rules.Defined(type);
        Update(accountId);
    }

    public Guid OrganizationId { get; private init; }
    public MappingType MappingType { get; private init; }
    public Guid AccountId { get; private set; }
    public void Update(Guid accountId) => AccountId = accountId;
}
