using Accounting.Domain;

namespace Accounting.Application;

internal sealed class CounterpartiesOperations(AccountingWork work)
{
    private IAccountingStore Store => work.Store;

    public Task<PartyView> CreateCustomer(PartyInput input, CancellationToken ct) =>
        Create(input, () => new Customer(work.Org, work.User, work.Now, input.Code, input.Name, input.Email), ct);

    public Task<PartyView> CreateSupplier(PartyInput input, CancellationToken ct) =>
        Create(input, () => new Supplier(work.Org, work.User, work.Now, input.Code, input.Name, input.Email), ct);

    public Task<PartyView> GetCustomerById(EntityKey input, CancellationToken ct) => Get<Customer>(input.Id, ct);
    public Task<PartyView> GetSupplierById(EntityKey input, CancellationToken ct) => Get<Supplier>(input.Id, ct);
    public Task<PagedPartyView> GetCustomers(PageInput input, CancellationToken ct) => List<Customer>(input, ct);
    public Task<PagedPartyView> GetSuppliers(PageInput input, CancellationToken ct) => List<Supplier>(input, ct);
    public Task<PartyView> UpdateCustomer(PartyChange input, CancellationToken ct) => Update<Customer>(input, ct);
    public Task<PartyView> UpdateSupplier(PartyChange input, CancellationToken ct) => Update<Supplier>(input, ct);
    public Task<Acknowledgement> DeleteCustomer(EntityKey input, CancellationToken ct) => Delete<Customer>(input.Id, ct);
    public Task<Acknowledgement> DeleteSupplier(EntityKey input, CancellationToken ct) => Delete<Supplier>(input.Id, ct);

    private async Task<PartyView> Create<T>(PartyInput input, Func<T> factory, CancellationToken ct) where T : Counterparty
    {
        await CheckCode<T>(input.Code, Guid.Empty, ct);
        var entity = factory();
        Store.Add(entity);
        return View(entity);
    }

    private async Task<PartyView> Get<T>(Guid id, CancellationToken ct) where T : Counterparty =>
        View(await work.Find(Store.Read<T>().Where(party => party.Id == id), ct));

    private async Task<PagedPartyView> List<T>(PageInput input, CancellationToken ct) where T : Counterparty
    {
        var query = Store.Read<T>();
        var term = Rules.Text(input.Search, 160).ToUpperInvariant();
        if (term.Length > 0) query = query.Where(party => party.Code.Contains(term) || party.Name.ToUpper().Contains(term));
        var page = await work.Page(query.OrderBy(party => party.Code).ThenBy(party => party.Id), input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    private async Task<PartyView> Update<T>(PartyChange input, CancellationToken ct) where T : Counterparty
    {
        var party = await work.Find(Store.Write<T>().Where(party => party.Id == input.Id), ct);
        await CheckCode<T>(input.Party.Code, input.Id, ct);
        party.Update(input.Party.Code, input.Party.Name, input.Party.Email, work.User, work.Now);
        return View(party);
    }

    private async Task<Acknowledgement> Delete<T>(Guid id, CancellationToken ct) where T : Counterparty
    {
        var party = await work.Find(Store.Write<T>().Where(party => party.Id == id), ct);
        Rules.Require(!await Store.Any(Store.Read<Invoice>().Where(invoice => invoice.CustomerId == id || invoice.SupplierId == id), ct),
            "VALIDATION_ERROR", "A counterparty with invoices cannot be deleted.");
        party.Delete(work.User, work.Now);
        return AccountingWork.Done;
    }

    private async Task CheckCode<T>(string value, Guid id, CancellationToken ct) where T : Counterparty
    {
        var code = Rules.Text(value, 32, true).ToUpperInvariant();
        Rules.Require(!await Store.Any(Store.Read<T>().Where(party => party.Id != id && party.Code == code), ct),
            "DUPLICATE_RESOURCE", "This counterparty code is already in use.");
    }

    private static PartyView View(Counterparty party) => new(party.Id, party.OrganizationId, party.Code, party.Name, party.Email);
}
