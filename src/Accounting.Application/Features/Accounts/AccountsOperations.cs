using Accounting.Domain;

namespace Accounting.Application;

internal sealed class AccountsOperations(AccountingWork work)
{
    private IAccountingStore Store => work.Store;

    public async Task<AccountView> CreateAccount(AccountInput input, CancellationToken ct)
    {
        await Check(input, null, ct);
        var entity = new Account(work.Org, work.User, work.Now, input.AccountCode, input.AccountName,
            input.AccountType, input.ParentAccountId, input.Description, input.IsPostingAccount, input.IsActive);
        Store.Add(entity);
        return View(entity);
    }

    public async Task<AccountView> GetAccountById(EntityKey input, CancellationToken ct) =>
        View(await work.Find(Store.Read<Account>().Where(account => account.Id == input.Id), ct));

    public async Task<PagedAccountView> GetAccounts(AccountFilter input, CancellationToken ct)
    {
        var query = Store.Read<Account>();
        if (input.AccountType is { } type) query = query.Where(account => account.AccountType == type);
        if (input.IsActive is { } active) query = query.Where(account => account.IsActive == active);
        if (input.ParentAccountId is { } parent) query = query.Where(account => account.ParentAccountId == parent);
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var term = Rules.Text(input.Search, 160).ToUpperInvariant();
            query = query.Where(account => account.AccountCode.Contains(term) || account.AccountName.ToUpper().Contains(term));
        }

        var ordered = (input.SortBy?.ToUpperInvariant(), input.Descending) switch
        {
            (null or "" or "ACCOUNTCODE", false) => query.OrderBy(account => account.AccountCode),
            (null or "" or "ACCOUNTCODE", true) => query.OrderByDescending(account => account.AccountCode),
            ("ACCOUNTNAME", false) => query.OrderBy(account => account.AccountName),
            ("ACCOUNTNAME", true) => query.OrderByDescending(account => account.AccountName),
            ("ACCOUNTTYPE", false) => query.OrderBy(account => account.AccountType),
            ("ACCOUNTTYPE", true) => query.OrderByDescending(account => account.AccountType),
            _ => throw new AccountingException("VALIDATION_ERROR", "Sort by AccountCode, AccountName or AccountType.")
        };
        var page = await work.Page(ordered.ThenBy(account => account.Id), input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<AccountView> UpdateAccount(AccountChange input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<Account>().Where(account => account.Id == input.Id), ct);
        await Check(input.Account, entity, ct);
        if (entity.AccountType != input.Account.AccountType)
            Rules.Require(!await Referenced(entity.Id, ct), "INVALID_ACCOUNT", "A referenced account cannot change type.");
        entity.Update(input.Account.AccountCode, input.Account.AccountName, input.Account.AccountType,
            input.Account.ParentAccountId, input.Account.Description, input.Account.IsPostingAccount,
            input.Account.IsActive, work.User, work.Now);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteAccount(EntityKey input, CancellationToken ct)
    {
        var entity = await work.Find(Store.Write<Account>().Where(account => account.Id == input.Id), ct);
        Rules.Require(!await Store.Any(Store.Read<Account>().Where(account => account.ParentAccountId == entity.Id), ct),
            "INVALID_ACCOUNT", "Remove subordinate accounts first.");
        Rules.Require(!await Referenced(entity.Id, ct), "INVALID_ACCOUNT", "This account has accounting references.");
        entity.Delete(work.User, work.Now);
        return AccountingWork.Done;
    }

    private async Task Check(AccountInput input, Account? existing, CancellationToken ct)
    {
        var code = Rules.Text(input.AccountCode, 32, true).ToUpperInvariant();
        var id = existing?.Id ?? Guid.Empty;
        Rules.Require(!await Store.Any(Store.Read<Account>().Where(account => account.AccountCode == code && account.Id != id), ct),
            "DUPLICATE_RESOURCE", "The account code is already in use.");
        if (input.ParentAccountId is null && existing is null) return;

        var accounts = await Store.List(Store.Read<Account>().Select(account =>
            new { account.Id, account.ParentAccountId, account.AccountType, account.IsPostingAccount }), ct);
        if (existing is not null)
        {
            Rules.Require(!accounts.Any(account => account.ParentAccountId == id
                && (input.IsPostingAccount || account.AccountType != input.AccountType)), "INVALID_ACCOUNT",
                "A parent account must be non-posting and have the same type as its children.");
        }

        var directory = accounts.ToDictionary(account => account.Id);
        var visited = new HashSet<Guid> { id };
        var parent = input.ParentAccountId;
        while (parent is { } parentId)
        {
            Rules.Require(visited.Add(parentId), "INVALID_ACCOUNT", "The account hierarchy cannot contain a cycle.");
            if (!directory.TryGetValue(parentId, out var account) || account.IsPostingAccount || account.AccountType != input.AccountType)
                throw new AccountingException("INVALID_ACCOUNT", "A parent must be a non-posting account of the same type.");
            parent = account.ParentAccountId;
        }
    }

    private async Task<bool> Referenced(Guid id, CancellationToken ct) =>
        await Store.Any(Store.Read<VoucherEntry>().Where(entry => entry.AccountId == id), ct)
        || await Store.Any(Store.Read<InvoiceItem>().Where(entry => entry.AccountId == id), ct)
        || await Store.Any(Store.Read<AccountMapping>().Where(mapping => mapping.AccountId == id), ct);

    internal static AccountView View(Account account) => new(account.Id, account.OrganizationId,
        account.AccountCode, account.AccountName, account.AccountType, account.ParentAccountId, account.Description,
        account.IsPostingAccount, account.IsActive, account.CreatedAt, account.CreatedBy, account.UpdatedAt,
        account.UpdatedBy, account.IsDeleted);
}
