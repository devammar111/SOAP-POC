using Accounting.Domain;

namespace Accounting.Application;

internal sealed class PeriodsOperations(AccountingWork work)
{
    private IAccountingStore Store => work.Store;

    public async Task<PeriodView> CreateAccountingPeriod(PeriodInput input, CancellationToken ct)
    {
        await CheckRange(input, Guid.Empty, ct);
        var entity = new AccountingPeriod(work.Org, input.Name, input.StartDate, input.EndDate, input.IsClosed);
        Store.Add(entity);
        return View(entity);
    }

    public async Task<PeriodView> GetAccountingPeriodById(EntityKey input, CancellationToken ct) =>
        View(await work.Find(Store.Read<AccountingPeriod>().Where(period => period.Id == input.Id), ct));

    public async Task<PagedPeriodView> GetAccountingPeriods(PageInput input, CancellationToken ct)
    {
        var query = Store.Read<AccountingPeriod>();
        var term = Rules.Text(input.Search, 100).ToUpperInvariant();
        if (term.Length > 0) query = query.Where(period => period.Name.ToUpper().Contains(term));
        var page = await work.Page(query.OrderByDescending(period => period.StartDate).ThenBy(period => period.Id),
            input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<PeriodView> UpdateAccountingPeriod(PeriodChange input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<AccountingPeriod>().Where(period => period.Id == input.Id), ct);
        var period = input.Period;
        await CheckRange(period, input.Id, ct);
        var outsideRange = Posted(entity).Where(row => row.TransactionDate < period.StartDate || row.TransactionDate > period.EndDate);
        Rules.Require(!await Store.Any(outsideRange, ct), "VALIDATION_ERROR", "A changed period must still cover all its postings.");
        var before = new { entity.IsClosed, entity.StartDate, entity.EndDate };
        entity.Update(period.Name, period.StartDate, period.EndDate, period.IsClosed);
        work.Audit(nameof(AccountingPeriod), entity.Id, "Update", before, new { entity.IsClosed, entity.StartDate, entity.EndDate });
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteAccountingPeriod(EntityKey input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<AccountingPeriod>().Where(period => period.Id == input.Id), ct);
        Rules.Require(!await Store.Any(Posted(entity), ct), "VALIDATION_ERROR", "A period with posted entries cannot be deleted.");
        Store.Remove(entity);
        return AccountingWork.Done;
    }

    private IQueryable<LedgerEntry> Posted(AccountingPeriod period) => Store.Read<LedgerEntry>().Where(row =>
        row.TransactionDate >= period.StartDate && row.TransactionDate <= period.EndDate);

    private async Task CheckRange(PeriodInput input, Guid id, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.StartDate, input.EndDate);
        Rules.Require(!await Store.Any(Store.Read<AccountingPeriod>().Where(period => period.Id != id
            && period.StartDate <= input.EndDate && period.EndDate >= input.StartDate), ct),
            "DUPLICATE_RESOURCE", "Accounting periods cannot overlap.");
    }

    private static PeriodView View(AccountingPeriod entity) =>
        new(entity.Id, entity.OrganizationId, entity.Name, entity.StartDate, entity.EndDate, entity.IsClosed);
}
