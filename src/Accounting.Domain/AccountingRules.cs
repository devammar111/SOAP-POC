namespace Accounting.Domain;

public enum AccountType { Asset = 1, Liability, Equity, Revenue, Expense }
public enum VoucherType { Journal = 1, Payment, Receipt, Contra, Sales, Purchase }
public enum VoucherStatus { Draft, PendingApproval, Approved, Posted, Rejected, Reversed, Cancelled }
public enum InvoiceType { Sales = 1, Purchase }
public enum InvoiceStatus { Draft, Approved, Issued, PartiallyPaid, Paid, Cancelled }
public enum PaymentMethod { Cash = 1, BankTransfer, Cheque, Card }
public enum PaymentStatus { Posted, Reversed }
public enum MappingType { Receivables = 1, Payables, OutputTax, InputTax, Cash, Bank }

public sealed class AccountingException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public static class Rules
{
    public const decimal MaxAmount = 999999999999999.9999m;

    public static void Require(bool condition, string code, string message)
    {
        if (!condition) throw new AccountingException(code, message);
    }

    public static decimal Amount(decimal value)
    {
        Require(value >= 0 && value <= MaxAmount && decimal.Round(value, 4) == value,
            "VALIDATION_ERROR", "Amounts must be nonnegative numeric(19,4) values.");
        return value;
    }

    public static decimal Round(decimal value) => Amount(decimal.Round(value, 4, MidpointRounding.AwayFromZero));

    public static string Text(string? value, int max, bool required = false)
    {
        var text = value?.Trim() ?? "";
        Require(text.Length <= max && (!required || text.Length > 0), "VALIDATION_ERROR",
            $"Text must contain {(required ? "1 to" : "at most")} {max} characters.");
        return text;
    }

    public static T Defined<T>(T value) where T : struct, Enum
    {
        Require(Enum.IsDefined(value), "VALIDATION_ERROR", $"Invalid {typeof(T).Name}.");
        return value;
    }

    public static void CheckVersion(Guid current, Guid expected) =>
        Require(current == expected, "CONCURRENCY_CONFLICT", "The record has changed. Read the latest version and retry.");

    public static void DifferentApprover(Guid creator, Guid approver) =>
        Require(creator != approver, "FORBIDDEN", "A creator cannot approve their own document.");
}

public interface ITenantRecord
{
    Guid OrganizationId { get; }
}

public interface ISoftDeleted
{
    bool IsDeleted { get; }
}

public abstract class AuditedRecord : ITenantRecord
{
    public Guid Id { get; protected init; } = Guid.NewGuid();
    public Guid OrganizationId { get; protected init; }
    public DateTime CreatedAt { get; protected init; }
    public Guid CreatedBy { get; protected init; }
    public DateTime? UpdatedAt { get; protected set; }
    public Guid? UpdatedBy { get; protected set; }

    protected void Touch(Guid user, DateTime now)
    {
        UpdatedBy = user;
        UpdatedAt = now;
    }
}
