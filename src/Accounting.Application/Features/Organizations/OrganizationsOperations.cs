using Accounting.Domain;

namespace Accounting.Application;

internal sealed class OrganizationsOperations(AccountingWork work, IOrganizationDirectory directory, VoucherPosting posting)
{
    private IAccountingStore Store => work.Store;

    public async Task<OrganizationView> CreateOrganization(OrganizationInput input, CancellationToken ct)
    {
        var entity = new Organization(Guid.NewGuid(), input.Name);
        Store.Add(entity);
        Store.Add(new AccountingSettings(entity.Id, "PKR"));
        await directory.AssignOwner(entity.Id, work.User, ct);
        work.Audit(nameof(Organization), entity.Id, "Create", null, new { entity.Name });
        return View(entity);
    }

    public async Task<OrganizationView> GetOrganizationById(EntityKey input, CancellationToken ct) =>
        View(await work.Find(Store.Read<Organization>().Where(org => org.Id == input.Id), ct));

    public async Task<PagedOrganizationView> GetOrganizations(PageInput input, CancellationToken ct)
    {
        var query = Store.Read<Organization>();
        var term = Rules.Text(input.Search, 160).ToUpperInvariant();
        if (term.Length > 0) query = query.Where(org => org.Name.ToUpper().Contains(term));
        var page = await work.Page(query.OrderBy(org => org.Name).ThenBy(org => org.Id), input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<OrganizationView> UpdateOrganization(OrganizationChange input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<Organization>().Where(org => org.Id == input.Id), ct);
        entity.Rename(input.Name);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteOrganization(EntityKey input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<Organization>().Where(org => org.Id == input.Id), ct);
        Rules.Require(!await Store.Any(Store.Read<Voucher>(), ct) && !await Store.Any(Store.Read<Invoice>(), ct),
            "VALIDATION_ERROR", "An organization with financial documents cannot be deleted.");
        entity.Delete();
        return AccountingWork.Done;
    }

    public async Task<SettingsView> CreateAccountingSettings(SettingsInput input, CancellationToken ct)
    {
        Rules.Require(!await Store.Any(Store.Read<AccountingSettings>(), ct), "DUPLICATE_RESOURCE", "Settings already exist.");
        var entity = new AccountingSettings(work.Org, input.BaseCurrency);
        Store.Add(entity);
        return View(entity);
    }

    public async Task<SettingsView> GetAccountingSettings(EmptyInput input, CancellationToken ct) =>
        View(await work.Find(Store.Read<AccountingSettings>(), ct));

    public async Task<SettingsView> UpdateAccountingSettings(SettingsInput input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<AccountingSettings>(), ct);
        entity.Update(input.BaseCurrency);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteAccountingSettings(EmptyInput input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<AccountingSettings>(), ct);
        Store.Remove(entity);
        return AccountingWork.Done;
    }

    public async Task<MappingView> CreateAccountMapping(MappingInput input, CancellationToken ct)
    {
        await ValidateMapping(input, ct);
        Rules.Require(!await Store.Any(Store.Read<AccountMapping>().Where(row => row.MappingType == input.MappingType), ct),
            "DUPLICATE_RESOURCE", "This account mapping already exists.");
        var entity = new AccountMapping(work.Org, input.MappingType, input.AccountId);
        Store.Add(entity);
        return View(entity);
    }

    public async Task<MappingView> GetAccountMapping(MappingKey input, CancellationToken ct) =>
        View(await work.Find(Store.Read<AccountMapping>().Where(row => row.MappingType == input.MappingType), ct));

    public async Task<MappingView[]> GetAccountMappings(EmptyInput input, CancellationToken ct) =>
        (await Store.List(Store.Read<AccountMapping>().OrderBy(row => row.MappingType), ct)).Select(View).ToArray();

    public async Task<MappingView> UpdateAccountMapping(MappingInput input, CancellationToken ct)
    {
        await ValidateMapping(input, ct);
        var entity = await work.Find(Store.Write<AccountMapping>().Where(row => row.MappingType == input.MappingType), ct);
        entity.Update(input.AccountId);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteAccountMapping(MappingKey input, CancellationToken ct)
    {
        Store.Remove(await work.Find(Store.Write<AccountMapping>().Where(row => row.MappingType == input.MappingType), ct));
        return AccountingWork.Done;
    }

    private Task ValidateMapping(MappingInput input, CancellationToken ct)
    {
        var type = Rules.Defined(input.MappingType) is MappingType.Receivables or MappingType.InputTax or MappingType.Cash or MappingType.Bank
            ? AccountType.Asset : AccountType.Liability;
        return posting.ValidateAccounts([input.AccountId], account => account.AccountType == type, ct);
    }

    private static MappingView View(AccountMapping entity) => new(entity.MappingType, entity.AccountId);
    private static SettingsView View(AccountingSettings entity) => new(entity.OrganizationId, entity.BaseCurrency);
    private static OrganizationView View(Organization entity) => new(entity.Id, entity.Name);
}
