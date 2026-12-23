using Accounting.Domain;

namespace Accounting.Application;

internal sealed class PaymentsOperations(AccountingWork work, VoucherPosting posting, VouchersOperations vouchers,
    InvoicesOperations invoices)
{
    private IAccountingStore Store => work.Store;

    public async Task<PaymentView> RecordPayment(PaymentInput input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(RecordPayment), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var invoice = await invoices.Find(input.InvoiceId, true, ct);
        var reference = Rules.Text(input.ReferenceNumber, 100, true).ToUpperInvariant();
        Rules.Require(!await Store.Any(Store.Read<Payment>().Where(payment => payment.ReferenceNumber == reference), ct),
            "DUPLICATE_TRANSACTION", "A payment already uses this reference number.");
        Rules.Require(input.PaymentDate >= invoice.InvoiceDate, "VALIDATION_ERROR", "A payment cannot predate its invoice.");
        var settlement = invoice.SettlementAccountId
            ?? throw new AccountingException("INVALID_INVOICE_STATUS", "The invoice has no settlement account.");
        Rules.Require(settlement != input.BankOrCashAccountId, "INVALID_ACCOUNT", "The payment account must differ from the settlement account.");
        await posting.ValidateAccounts([input.BankOrCashAccountId], account => account.AccountType == AccountType.Asset, ct);
        var cashOrBank = Store.Read<AccountMapping>().Where(mapping =>
            (mapping.MappingType == MappingType.Cash || mapping.MappingType == MappingType.Bank)
            && mapping.AccountId == input.BankOrCashAccountId);
        Rules.Require(await Store.Any(cashOrBank, ct), "INVALID_ACCOUNT",
            "The payment account must be configured as Cash or Bank.");
        var amount = Rules.Amount(input.Amount);
        var before = new { invoice.PaidAmount, invoice.OutstandingAmount };
        invoice.ApplyPayment(amount, work.User, work.Now);

        var sales = invoice.InvoiceType == InvoiceType.Sales;
        var voucher = await posting.Automatic(sales ? VoucherType.Receipt : VoucherType.Payment, input.PaymentDate,
            invoice.CurrencyCode, reference, $"Payment on {invoice.InvoiceNumber}",
            [InvoicesOperations.Line(input.BankOrCashAccountId, amount, sales, "Cash or bank", reference),
             InvoicesOperations.Line(settlement, amount, !sales, "Invoice settlement", reference)], ct);
        var entity = new Payment(work.Org, await work.Number("PAY", ct), invoice.Id, input.PaymentDate, amount,
            input.PaymentMethod, reference, input.BankOrCashAccountId, voucher.Id, work.User, work.Now);
        Store.Add(entity);
        work.Complete(record, entity.Id);
        work.Audit(nameof(Payment), entity.Id, "Record", before, new { invoice.PaidAmount, invoice.OutstandingAmount, entity.VoucherId });
        return View(entity);
    }

    public async Task<PaymentView> ReversePayment(PaymentReversal input, CancellationToken ct)
    {
        var (replay, record) = await work.Idempotency(nameof(ReversePayment), input.IdempotencyKey, input, ct);
        if (replay is { } id) return View(await Find(id, false, ct));
        var entity = await Find(input.Id, true, ct);
        Rules.Require(entity.Status == PaymentStatus.Posted, "DUPLICATE_TRANSACTION", "The payment was already reversed.");
        var invoice = await invoices.Find(entity.InvoiceId, true, ct);
        var before = new { invoice.PaidAmount, invoice.OutstandingAmount };
        var reversal = await posting.Reverse(await vouchers.Find(entity.VoucherId, true, ct), input.Date, ct);
        entity.Reverse(reversal.Id, input.Date);
        invoice.ReversePayment(entity.Amount, work.User, work.Now);
        work.Complete(record, entity.Id);
        work.Audit(nameof(Payment), entity.Id, "Reverse", before,
            new { invoice.PaidAmount, invoice.OutstandingAmount, entity.ReversalVoucherId });
        return View(entity);
    }

    public async Task<PaymentView> GetPaymentById(EntityKey input, CancellationToken ct) =>
        View(await Find(input.Id, false, ct));

    public async Task<PagedPaymentView> GetPayments(PaymentFilter input, CancellationToken ct)
    {
        AccountingWork.DateBounds(input.From, input.To);
        var query = Store.Read<Payment>();
        if (input.InvoiceId is { } invoice) query = query.Where(row => row.InvoiceId == invoice);
        if (input.Status is { } status) query = query.Where(row => row.Status == status);
        if (input.From is { } from) query = query.Where(row => row.PaymentDate >= from);
        if (input.To is { } to) query = query.Where(row => row.PaymentDate <= to);
        var page = await work.Page(query.OrderByDescending(row => row.PaymentDate).ThenBy(row => row.Id),
            input.Page, input.PageSize, ct);
        return new(page.Items.Select(View).ToArray(), page.Page, page.Size, page.Count);
    }

    public async Task<PagedPaymentView> GetPaymentsByInvoice(PaymentFilter input, CancellationToken ct)
    {
        Rules.Require(input.InvoiceId is not null, "VALIDATION_ERROR", "An invoice ID is required.");
        await work.Find(Store.Read<Invoice>().Where(invoice => invoice.Id == input.InvoiceId), ct);
        return await GetPayments(input, ct);
    }

    private Task<Payment> Find(Guid id, bool tracked, CancellationToken ct) =>
        work.Find((tracked ? Store.Write<Payment>() : Store.Read<Payment>()).Where(row => row.Id == id), ct);

    private static PaymentView View(Payment entity) => new(entity.Id, entity.OrganizationId, entity.PaymentNumber,
        entity.InvoiceId, entity.PaymentDate, entity.Amount, entity.PaymentMethod, entity.ReferenceNumber, entity.BankOrCashAccountId,
        entity.VoucherId, entity.Status, entity.ReversalVoucherId, entity.ReversedOn, entity.CreatedAt, entity.CreatedBy);
}
