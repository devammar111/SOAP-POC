using Accounting.Domain;

namespace Accounting.Application;

internal sealed class VouchersOperations(AccountingWork work, VoucherPosting posting)
{
    private IAccountingStore Store => work.Store;

    public async Task<VoucherView> CreateVoucher(VoucherInput input, CancellationToken ct) =>
        View(await posting.New(input.VoucherType, input.VoucherDate, await work.Currency(input.CurrencyCode, ct),
            input.ReferenceNumber, input.Description, Entries(input), ct));

    public async Task<VoucherView> GetVoucherById(EntityKey input, CancellationToken ct) =>
        View(await Find(input.Id, false, ct));

    public async Task<PagedVoucherView> GetVouchers(VoucherFilter input, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        var query = Store.Vouchers(false);
        if (input.VoucherType is { } type) query = query.Where(row => row.VoucherType == type);
        if (input.Status is { } status) query = query.Where(row => row.Status == status);
        if (input.From is { } from) query = query.Where(row => row.VoucherDate >= from);
        if (input.To is { } to) query = query.Where(row => row.VoucherDate <= to);
        if (!string.IsNullOrWhiteSpace(input.ReferenceNumber))
            query = query.Where(row => row.ReferenceNumber == input.ReferenceNumber);
        var page = await work.Page(query.OrderByDescending(row => row.VoucherDate).ThenBy(row => row.Id),
            input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<VoucherView> UpdateVoucher(VoucherChange input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.EnsureDraft();
        var voucher = input.Voucher;
        Rules.Require(voucher.VoucherType == entity.VoucherType
            && await work.Currency(voucher.CurrencyCode, ct) == entity.CurrencyCode, "VALIDATION_ERROR",
            "A voucher's type and currency are fixed at creation.");
        var entries = Entries(voucher);
        await posting.ValidateAccounts(entries.Select(entry => entry.AccountId), _ => true, ct);
        foreach (var entry in entity.Entries.ToArray()) Store.Remove(entry);
        entity.Replace(voucher.VoucherType, voucher.VoucherDate, voucher.ReferenceNumber, voucher.Description, entries, work.User, work.Now);
        foreach (var entry in entity.Entries) Store.Add(entry);
        return View(entity);
    }

    public async Task<Acknowledgement> DeleteVoucher(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.EnsureDraft();
        foreach (var entry in entity.Entries) Store.Remove(entry);
        Store.Remove(entity);
        return AccountingWork.Done;
    }

    public async Task<VoucherView> SubmitVoucherForApproval(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        await posting.ValidateAccounts(entity.Entries.Select(entry => entry.AccountId), _ => true, ct);
        entity.Submit(work.User, work.Now);
        return View(entity);
    }

    public async Task<VoucherView> ApproveVoucher(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.Approve(work.User, work.Now);
        work.Audit(nameof(Voucher), entity.Id, "Approve", new { Status = VoucherStatus.PendingApproval }, new { entity.Status });
        return View(entity);
    }

    public async Task<VoucherView> RejectVoucher(VersionKey input, CancellationToken ct)
    {
        var entity = await Version(input.Id, input.Version, ct);
        entity.Reject(work.User, work.Now);
        work.Audit(nameof(Voucher), entity.Id, "Reject", new { Status = VoucherStatus.PendingApproval }, new { entity.Status });
        return View(entity);
    }

    public async Task<VoucherView> PostVoucher(DocumentAction input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(PostVoucher), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var entity = await Find(input.Id, true, ct);
        Rules.Require(entity.Status is not (VoucherStatus.Posted or VoucherStatus.Reversed),
            "DUPLICATE_TRANSACTION", "This voucher was already posted.");
        Rules.CheckVersion(entity.ConcurrencyVersion, input.Version);
        await posting.Post(entity, ct);
        work.Complete(record, entity.Id);
        return View(entity);
    }

    public async Task<VoucherView> ReverseVoucher(DocumentReversal input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(ReverseVoucher), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var original = await Version(input.Id, input.Version, ct);
        var linkedInvoice = Store.Read<Invoice>().Where(invoice => invoice.LinkedVoucherId == original.Id);
        var linkedPayment = Store.Read<Payment>().Where(payment => payment.VoucherId == original.Id);
        Rules.Require(!await Store.Any(linkedInvoice, ct) && !await Store.Any(linkedPayment, ct), "INVALID_VOUCHER_STATUS",
            "Reverse this voucher through its invoice or payment workflow.");
        var reversal = await posting.Reverse(original, input.Date, ct);
        work.Complete(record, reversal.Id);
        return View(reversal);
    }

    internal Task<Voucher> Find(Guid id, bool tracked, CancellationToken ct) =>
        work.Find(Store.Vouchers(tracked).Where(row => row.Id == id), ct);

    private async Task<Voucher> Version(Guid id, Guid version, CancellationToken ct)
    {
        var entity = await Find(id, true, ct);
        Rules.CheckVersion(entity.ConcurrencyVersion, version);
        return entity;
    }

    private static EntryInput[] Entries(VoucherInput input)
    {
        var lines = input.Entries ?? [];
        Rules.Require(lines.Length <= 500, "VALIDATION_ERROR", "A voucher supports at most 500 entries.");
        return lines.Select(entry => new EntryInput(entry.AccountId, entry.DebitAmount, entry.CreditAmount,
            entry.Description, entry.ReferenceNumber)).ToArray();
    }

    private static VoucherView View(Voucher entity) => new(entity.Id, entity.OrganizationId, entity.VoucherNumber,
        entity.VoucherType, entity.VoucherDate, entity.ReferenceNumber, entity.Description, entity.Status,
        entity.TotalDebit, entity.TotalCredit, entity.CurrencyCode, entity.CreatedAt, entity.CreatedBy,
        entity.UpdatedAt, entity.UpdatedBy, entity.ApprovedAt, entity.ApprovedBy, entity.PostedAt, entity.PostedBy,
        entity.ReversalOfVoucherId, entity.ConcurrencyVersion, entity.Entries.OrderBy(entry => entry.Id).Select(entry =>
            new EntryView(entry.Id, entry.AccountId, entry.DebitAmount, entry.CreditAmount, entry.Description,
                entry.ReferenceNumber)).ToArray());
}
