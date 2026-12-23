using Accounting.Domain;

namespace Accounting.Application;

internal sealed class InvoicesOperations(AccountingWork work, VoucherPosting posting, VouchersOperations vouchers)
{
    private IAccountingStore Store => work.Store;

    public async Task<InvoiceView> CreateInvoice(InvoiceInput input, CancellationToken ct)
    {
        var items = await Validate(input, ct);
        var currency = await work.Currency(input.CurrencyCode, ct);
        var number = await work.Number($"INV-{input.InvoiceType.ToString().ToUpperInvariant()}", ct);
        var invoice = new Invoice(work.Org, number, input.InvoiceType, input.PartyId, input.InvoiceDate, input.DueDate,
            currency, input.ReferenceNumber, input.Notes, items, work.User, work.Now);
        Store.Add(invoice);
        return View(invoice);
    }

    public async Task<InvoiceView> GetInvoiceById(EntityKey input, CancellationToken ct) =>
        View(await Find(input.Id, false, ct));

    public Task<PagedInvoiceView> GetInvoices(InvoiceFilter input, CancellationToken ct) => List(input, false, ct);
    public Task<PagedInvoiceView> GetOutstandingInvoices(InvoiceFilter input, CancellationToken ct) => List(input, true, ct);
    public Task<PagedInvoiceView> GetInvoicesByCustomer(InvoiceFilter input, CancellationToken ct) =>
        List(input with { InvoiceType = InvoiceType.Sales, PartyId = RequireParty(input.PartyId) }, false, ct);
    public Task<PagedInvoiceView> GetInvoicesBySupplier(InvoiceFilter input, CancellationToken ct) =>
        List(input with { InvoiceType = InvoiceType.Purchase, PartyId = RequireParty(input.PartyId) }, false, ct);

    private async Task<PagedInvoiceView> List(InvoiceFilter input, bool outstanding, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        var query = Store.Invoices(false);
        if (input.InvoiceType is { } type) query = query.Where(row => row.InvoiceType == type);
        if (input.Status is { } status) query = query.Where(row => row.Status == status);
        if (input.PartyId is { } party) query = query.Where(row => row.CustomerId == party || row.SupplierId == party);
        if (input.From is { } from) query = query.Where(row => row.InvoiceDate >= from);
        if (input.To is { } to) query = query.Where(row => row.InvoiceDate <= to);
        if (outstanding) query = query.Where(row => row.LinkedVoucherId != null && row.OutstandingAmount > 0);
        var page = await work.Page(query.OrderByDescending(row => row.InvoiceDate).ThenBy(row => row.Id),
            input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<InvoiceView> UpdateInvoice(InvoiceChange input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.EnsureDraft();
        var invoice = input.Invoice;
        Rules.Require(entity.InvoiceType == invoice.InvoiceType
            && entity.CurrencyCode == await work.Currency(invoice.CurrencyCode, ct), "VALIDATION_ERROR",
            "An invoice's type and currency are fixed at creation.");
        var items = await Validate(invoice, ct);
        foreach (var item in entity.Items.ToArray()) Store.Remove(item);
        entity.Replace(invoice.PartyId, invoice.InvoiceDate, invoice.DueDate, invoice.ReferenceNumber,
            invoice.Notes, items, work.User, work.Now);
        foreach (var item in entity.Items) Store.Add(item);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteInvoice(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.EnsureDraft();
        foreach (var item in entity.Items) Store.Remove(item);
        Store.Remove(entity);
        return AccountingWork.Done;
    }

    public async Task<InvoiceView> ApproveInvoice(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.Approve(work.User, work.Now);
        work.Audit(nameof(Invoice), entity.Id, "Approve", new { Status = InvoiceStatus.Draft }, new { entity.Status });
        return View(entity);
    }

    public async Task<InvoiceView> IssueInvoice(DocumentAction input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(IssueInvoice), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var invoice = await Version(input.Id, input.Version, ct);
        Rules.Require(invoice.Status == InvoiceStatus.Approved, "INVALID_INVOICE_STATUS", "Issuing requires an approved invoice.");
        var sales = invoice.InvoiceType == InvoiceType.Sales;
        var settlement = await Mapped(sales ? MappingType.Receivables : MappingType.Payables, ct);
        await posting.ValidateAccounts(invoice.Items.Select(item => item.AccountId),
            account => sales ? account.AccountType == AccountType.Revenue : account.AccountType is AccountType.Expense or AccountType.Asset, ct);

        var entries = new List<EntryInput>
        {
            Line(settlement, invoice.TotalAmount, sales, "Invoice settlement", invoice.InvoiceNumber)
        };
        entries.AddRange(invoice.Items.GroupBy(item => item.AccountId)
            .Select(group => (group.Key, Net: group.Sum(item => item.GrossAmount - item.DiscountAmount)))
            .Where(group => group.Net > 0)
            .Select(group => Line(group.Key, group.Net, !sales, "Invoice net amount", invoice.InvoiceNumber)));
        if (invoice.TaxAmount > 0)
        {
            var tax = await Mapped(sales ? MappingType.OutputTax : MappingType.InputTax, ct);
            entries.Add(Line(tax, invoice.TaxAmount, !sales, "Invoice tax", invoice.InvoiceNumber));
        }

        var voucher = await posting.Automatic(sales ? VoucherType.Sales : VoucherType.Purchase, invoice.InvoiceDate,
            invoice.CurrencyCode, invoice.InvoiceNumber, "Invoice issuance", entries.ToArray(), ct);
        invoice.Issue(voucher.Id, settlement, work.User, work.Now);
        work.Complete(record, invoice.Id);
        work.Audit(nameof(Invoice), invoice.Id, "Issue", new { Status = InvoiceStatus.Approved },
            new { invoice.Status, invoice.LinkedVoucherId, invoice.TotalAmount });
        return View(invoice);
    }

    public async Task<InvoiceView> CancelInvoice(DocumentReversal input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(CancelInvoice), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var invoice = await Version(input.Id, input.Version, ct);
        var prior = invoice.Status;
        Voucher? reversal = null;
        if (invoice.LinkedVoucherId is { } original)
        {
            Rules.Require(invoice.Status == InvoiceStatus.Issued && invoice.PaidAmount == 0, "INVALID_INVOICE_STATUS",
                "Reverse all payments before cancelling an issued invoice.");
            Rules.Require(!await Store.Any(Store.Read<Payment>().Where(payment => payment.InvoiceId == invoice.Id
                && (payment.ReversedOn == null || payment.ReversedOn > input.Date)), ct), "INVALID_INVOICE_STATUS",
                "Cancellation cannot predate the reversal of an applied payment.");
            reversal = await posting.Reverse(await vouchers.Find(original, true, ct), input.Date, ct);
        }
        invoice.Cancel(reversal?.Id, reversal is null ? null : input.Date, work.User, work.Now);
        work.Complete(record, invoice.Id);
        work.Audit(nameof(Invoice), invoice.Id, "Cancel", new { Status = prior }, new { invoice.Status, invoice.CancellationVoucherId });
        return View(invoice);
    }

    internal Task<Invoice> Find(Guid id, bool tracked, CancellationToken ct) =>
        work.Find(Store.Invoices(tracked).Where(row => row.Id == id), ct);

    internal static EntryInput Line(Guid account, decimal amount, bool debit, string description, string reference) =>
        new(account, debit ? amount : 0, debit ? 0 : amount, description, reference);

    private async Task<Guid> Mapped(MappingType type, CancellationToken ct)
    {
        var entity = await Store.First(Store.Read<AccountMapping>().Where(mapping => mapping.MappingType == type), ct);
        return entity?.AccountId ?? throw new AccountingException("INVALID_ACCOUNT", $"The {type} account mapping is required.");
    }

    private async Task<Invoice> Version(Guid id, Guid version, CancellationToken ct)
    {
        var entity = await Find(id, true, ct);
        Rules.CheckVersion(entity.ConcurrencyVersion, version);
        return entity;
    }

    private async Task<ItemInput[]> Validate(InvoiceInput input, CancellationToken ct)
    {
        var sales = Rules.Defined(input.InvoiceType) == InvoiceType.Sales;
        var partyFound = sales
            ? await Store.Any(Store.Read<Customer>().Where(row => row.Id == input.PartyId), ct)
            : await Store.Any(Store.Read<Supplier>().Where(row => row.Id == input.PartyId), ct);
        Rules.Require(partyFound, "RESOURCE_NOT_FOUND", "The requested counterparty was not found.");
        var items = input.Items ?? [];
        Rules.Require(items.Length is >= 1 and <= 200, "VALIDATION_ERROR", "Supply between 1 and 200 invoice items.");
        await posting.ValidateAccounts(items.Select(item => item.AccountId),
            account => sales ? account.AccountType == AccountType.Revenue : account.AccountType is AccountType.Expense or AccountType.Asset, ct);
        return items.Select(item => new ItemInput(item.ItemCode, item.Description, item.Quantity, item.UnitPrice,
            item.DiscountAmount, item.TaxRate, item.AccountId)).ToArray();
    }

    private static Guid RequireParty(Guid? id) => id is { } value && value != Guid.Empty
        ? value : throw new AccountingException("VALIDATION_ERROR", "A counterparty ID is required.");

    private static InvoiceView View(Invoice entity) => new(entity.Id, entity.OrganizationId, entity.InvoiceNumber,
        entity.InvoiceType, entity.CustomerId, entity.SupplierId, entity.InvoiceDate, entity.DueDate, entity.ReferenceNumber,
        entity.CurrencyCode, entity.SubTotal, entity.DiscountAmount, entity.TaxAmount, entity.TotalAmount, entity.PaidAmount,
        entity.OutstandingAmount, entity.Status, entity.LinkedVoucherId, entity.CancellationVoucherId, entity.Notes,
        entity.CreatedAt, entity.CreatedBy, entity.UpdatedAt, entity.UpdatedBy, entity.ConcurrencyVersion,
        entity.Items.OrderBy(item => item.Id).Select(item => new ItemView(item.Id, item.ItemCode, item.Description,
            item.Quantity, item.UnitPrice, item.DiscountAmount, item.TaxRate, item.TaxAmount, item.LineTotal, item.AccountId)).ToArray());
}
