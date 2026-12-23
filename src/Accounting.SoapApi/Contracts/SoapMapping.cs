using System.Globalization;
using Accounting.Domain;
using App = Accounting.Application;

namespace Accounting.SoapApi.Contracts;

internal static class SoapMapping
{
    public static App.LoginInput ToApp(LoginInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.UsernameOrEmail ?? "",
            input.Password ?? "",
            ParseId(input.OrganizationId));
    }

    public static App.RefreshInput ToApp(RefreshInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.RefreshToken ?? "");
    }

    public static App.ChangePasswordInput ToApp(ChangePasswordInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.CurrentPassword ?? "",
            input.NewPassword ?? "");
    }

    public static App.EmptyInput ToApp(EmptyInput? input)
    {
        return new();
    }

    public static App.UserInput ToApp(UserInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Username ?? "",
            input.Email ?? "",
            input.Password ?? "",
            (input.Roles ?? []));
    }

    public static App.EntityKey ToApp(EntityKey? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id));
    }

    public static App.PageInput ToApp(PageInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.Search);
    }

    public static App.UserRolesInput ToApp(UserRolesInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.UserId),
            (input.Roles ?? []));
    }

    public static App.OrganizationInput ToApp(OrganizationInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Name ?? "");
    }

    public static App.OrganizationChange ToApp(OrganizationChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            input.Name ?? "");
    }

    public static App.SettingsInput ToApp(SettingsInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.BaseCurrency ?? "");
    }

    public static App.MappingInput ToApp(MappingInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseEnum<MappingType>(input.MappingType),
            ParseId(input.AccountId));
    }

    public static App.MappingKey ToApp(MappingKey? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseEnum<MappingType>(input.MappingType));
    }

    public static App.AccountInput ToApp(AccountInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.AccountCode ?? "",
            input.AccountName ?? "",
            ParseEnum<AccountType>(input.AccountType),
            input.ParentAccountId is { } parentaccountid ? ParseId(parentaccountid) : null,
            input.Description,
            input.IsPostingAccount,
            input.IsActive);
    }

    public static App.AccountFilter ToApp(AccountFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.Search,
            input.SortBy,
            input.Descending,
            input.AccountType is { } accounttype ? ParseEnum<AccountType>(accounttype) : null,
            input.IsActive,
            input.ParentAccountId is { } parentaccountid ? ParseId(parentaccountid) : null);
    }

    public static App.AccountChange ToApp(AccountChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ToApp(input.Account));
    }

    public static App.VoucherInput ToApp(VoucherInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseEnum<VoucherType>(input.VoucherType),
            ParseDate(input.VoucherDate),
            input.CurrencyCode ?? "",
            input.ReferenceNumber,
            input.Description,
            (input.Entries ?? []).Select(ToApp).ToArray());
    }

    public static App.EntryData ToApp(EntryData? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.AccountId),
            input.DebitAmount,
            input.CreditAmount,
            input.Description,
            input.ReferenceNumber);
    }

    public static App.VoucherFilter ToApp(VoucherFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.VoucherType is { } vouchertype ? ParseEnum<VoucherType>(vouchertype) : null,
            input.Status is { } status ? ParseEnum<VoucherStatus>(status) : null,
            input.From is { } from ? ParseDate(from) : null,
            input.To is { } to ? ParseDate(to) : null,
            input.ReferenceNumber);
    }

    public static App.VoucherChange ToApp(VoucherChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseId(input.Version),
            ToApp(input.Voucher));
    }

    public static App.VersionKey ToApp(VersionKey? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseId(input.Version));
    }

    public static App.DocumentAction ToApp(DocumentAction? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseId(input.Version),
            input.IdempotencyKey ?? "");
    }

    public static App.DocumentReversal ToApp(DocumentReversal? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseId(input.Version),
            ParseDate(input.Date),
            input.IdempotencyKey ?? "");
    }

    public static App.LedgerFilter ToApp(LedgerFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.AccountId is { } accountid ? ParseId(accountid) : null,
            input.From is { } from ? ParseDate(from) : null,
            input.To is { } to ? ParseDate(to) : null,
            input.VoucherType is { } vouchertype ? ParseEnum<VoucherType>(vouchertype) : null,
            input.ReferenceNumber);
    }

    public static App.BalanceInput ToApp(BalanceInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.AccountId),
            ParseDate(input.From),
            ParseDate(input.To));
    }

    public static App.DateRange ToApp(DateRange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseDate(input.From),
            ParseDate(input.To));
    }

    public static App.InvoiceInput ToApp(InvoiceInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseEnum<InvoiceType>(input.InvoiceType),
            ParseId(input.PartyId),
            ParseDate(input.InvoiceDate),
            ParseDate(input.DueDate),
            input.CurrencyCode ?? "",
            input.ReferenceNumber,
            input.Notes,
            (input.Items ?? []).Select(ToApp).ToArray());
    }

    public static App.ItemData ToApp(ItemData? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.ItemCode ?? "",
            input.Description ?? "",
            input.Quantity,
            input.UnitPrice,
            input.DiscountAmount,
            input.TaxRate,
            ParseId(input.AccountId));
    }

    public static App.InvoiceFilter ToApp(InvoiceFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.InvoiceType is { } invoicetype ? ParseEnum<InvoiceType>(invoicetype) : null,
            input.Status is { } status ? ParseEnum<InvoiceStatus>(status) : null,
            input.PartyId is { } partyid ? ParseId(partyid) : null,
            input.From is { } from ? ParseDate(from) : null,
            input.To is { } to ? ParseDate(to) : null);
    }

    public static App.InvoiceChange ToApp(InvoiceChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseId(input.Version),
            ToApp(input.Invoice));
    }

    public static App.PaymentInput ToApp(PaymentInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.InvoiceId),
            ParseDate(input.PaymentDate),
            input.Amount,
            ParseEnum<PaymentMethod>(input.PaymentMethod),
            input.ReferenceNumber ?? "",
            ParseId(input.BankOrCashAccountId),
            input.IdempotencyKey ?? "");
    }

    public static App.PaymentFilter ToApp(PaymentFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Page,
            input.PageSize,
            input.InvoiceId is { } invoiceid ? ParseId(invoiceid) : null,
            input.From is { } from ? ParseDate(from) : null,
            input.To is { } to ? ParseDate(to) : null,
            input.Status is { } status ? ParseEnum<PaymentStatus>(status) : null);
    }

    public static App.PaymentReversal ToApp(PaymentReversal? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ParseDate(input.Date),
            input.IdempotencyKey ?? "");
    }

    public static App.PartyInput ToApp(PartyInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Code ?? "",
            input.Name ?? "",
            input.Email);
    }

    public static App.PartyChange ToApp(PartyChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ToApp(input.Party));
    }

    public static App.PeriodInput ToApp(PeriodInput? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(input.Name ?? "",
            ParseDate(input.StartDate),
            ParseDate(input.EndDate),
            input.IsClosed);
    }

    public static App.PeriodChange ToApp(PeriodChange? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.Id),
            ToApp(input.Period));
    }

    public static App.AsOf ToApp(AsOf? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseDate(input.Date));
    }

    public static App.StatementFilter ToApp(StatementFilter? input)
    {
        if (input is null) throw Invalid("Request data is required.");
        return new(ParseId(input.PartyId),
            ParseDate(input.From),
            ParseDate(input.To),
            input.Page,
            input.PageSize);
    }

    public static TokenView ToWire(App.TokenView output) => new()
    {
        AccessToken = output.AccessToken,
        RefreshToken = output.RefreshToken,
        TokenType = output.TokenType,
        ExpiresAt = output.ExpiresAt,
        UserId = FormatId(output.UserId),
        Username = output.Username,
        OrganizationId = FormatId(output.OrganizationId),
        Roles = output.Roles,
        Permissions = output.Permissions
    };

    public static Acknowledgement ToWire(App.Acknowledgement output) => new()
    {
        Succeeded = output.Succeeded
    };

    public static UserView ToWire(App.UserView output) => new()
    {
        UserId = FormatId(output.UserId),
        Username = output.Username,
        Email = output.Email,
        OrganizationId = FormatId(output.OrganizationId),
        Roles = output.Roles,
        Permissions = output.Permissions
    };

    public static PagedUserView ToWire(App.PagedUserView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static OrganizationView ToWire(App.OrganizationView output) => new()
    {
        Id = FormatId(output.Id),
        Name = output.Name
    };

    public static PagedOrganizationView ToWire(App.PagedOrganizationView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static SettingsView ToWire(App.SettingsView output) => new()
    {
        OrganizationId = FormatId(output.OrganizationId),
        BaseCurrency = output.BaseCurrency
    };

    public static MappingView ToWire(App.MappingView output) => new()
    {
        MappingType = output.MappingType.ToString(),
        AccountId = FormatId(output.AccountId)
    };

    public static AccountView ToWire(App.AccountView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        AccountCode = output.AccountCode,
        AccountName = output.AccountName,
        AccountType = output.AccountType.ToString(),
        ParentAccountId = output.ParentAccountId is { } parentaccountid ? FormatId(parentaccountid) : null,
        Description = output.Description,
        IsPostingAccount = output.IsPostingAccount,
        IsActive = output.IsActive,
        CreatedAt = output.CreatedAt,
        CreatedBy = FormatId(output.CreatedBy),
        UpdatedAt = output.UpdatedAt,
        UpdatedBy = output.UpdatedBy is { } updatedby ? FormatId(updatedby) : null,
        IsDeleted = output.IsDeleted
    };

    public static PagedAccountView ToWire(App.PagedAccountView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static VoucherView ToWire(App.VoucherView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        VoucherNumber = output.VoucherNumber,
        VoucherType = output.VoucherType.ToString(),
        VoucherDate = FormatDate(output.VoucherDate),
        ReferenceNumber = output.ReferenceNumber,
        Description = output.Description,
        Status = output.Status.ToString(),
        TotalDebit = output.TotalDebit,
        TotalCredit = output.TotalCredit,
        CurrencyCode = output.CurrencyCode,
        CreatedAt = output.CreatedAt,
        CreatedBy = FormatId(output.CreatedBy),
        UpdatedAt = output.UpdatedAt,
        UpdatedBy = output.UpdatedBy is { } updatedby ? FormatId(updatedby) : null,
        ApprovedAt = output.ApprovedAt,
        ApprovedBy = output.ApprovedBy is { } approvedby ? FormatId(approvedby) : null,
        PostedAt = output.PostedAt,
        PostedBy = output.PostedBy is { } postedby ? FormatId(postedby) : null,
        ReversalOfVoucherId = output.ReversalOfVoucherId is { } reversalofvoucherid ? FormatId(reversalofvoucherid) : null,
        ConcurrencyVersion = FormatId(output.ConcurrencyVersion),
        Entries = output.Entries.Select(ToWire).ToArray()
    };

    public static EntryView ToWire(App.EntryView output) => new()
    {
        Id = FormatId(output.Id),
        AccountId = FormatId(output.AccountId),
        DebitAmount = output.DebitAmount,
        CreditAmount = output.CreditAmount,
        Description = output.Description,
        ReferenceNumber = output.ReferenceNumber
    };

    public static PagedVoucherView ToWire(App.PagedVoucherView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static PagedLedgerView ToWire(App.PagedLedgerView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static LedgerView ToWire(App.LedgerView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        AccountId = FormatId(output.AccountId),
        VoucherId = FormatId(output.VoucherId),
        VoucherEntryId = FormatId(output.VoucherEntryId),
        VoucherType = output.VoucherType.ToString(),
        TransactionDate = FormatDate(output.TransactionDate),
        ReferenceNumber = output.ReferenceNumber,
        Description = output.Description,
        DebitAmount = output.DebitAmount,
        CreditAmount = output.CreditAmount,
        CurrencyCode = output.CurrencyCode,
        CreatedAt = output.CreatedAt,
        CreatedBy = FormatId(output.CreatedBy)
    };

    public static BalanceView ToWire(App.BalanceView output) => new()
    {
        AccountId = FormatId(output.AccountId),
        CurrencyCode = output.CurrencyCode,
        OpeningBalance = output.OpeningBalance,
        PeriodDebit = output.PeriodDebit,
        PeriodCredit = output.PeriodCredit,
        ClosingBalance = output.ClosingBalance
    };

    public static TrialView ToWire(App.TrialView output) => new()
    {
        CurrencyCode = output.CurrencyCode,
        Lines = output.Lines.Select(ToWire).ToArray(),
        TotalDebit = output.TotalDebit,
        TotalCredit = output.TotalCredit
    };

    public static TrialLine ToWire(App.TrialLine output) => new()
    {
        AccountId = FormatId(output.AccountId),
        AccountCode = output.AccountCode,
        AccountName = output.AccountName,
        AccountType = output.AccountType.ToString(),
        OpeningBalance = output.OpeningBalance,
        PeriodDebit = output.PeriodDebit,
        PeriodCredit = output.PeriodCredit,
        ClosingDebit = output.ClosingDebit,
        ClosingCredit = output.ClosingCredit
    };

    public static GeneralLedgerView ToWire(App.GeneralLedgerView output) => new()
    {
        Entries = ToWire(output.Entries),
        Balances = output.Balances.Select(ToWire).ToArray()
    };

    public static InvoiceView ToWire(App.InvoiceView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        InvoiceNumber = output.InvoiceNumber,
        InvoiceType = output.InvoiceType.ToString(),
        CustomerId = output.CustomerId is { } customerid ? FormatId(customerid) : null,
        SupplierId = output.SupplierId is { } supplierid ? FormatId(supplierid) : null,
        InvoiceDate = FormatDate(output.InvoiceDate),
        DueDate = FormatDate(output.DueDate),
        ReferenceNumber = output.ReferenceNumber,
        CurrencyCode = output.CurrencyCode,
        SubTotal = output.SubTotal,
        DiscountAmount = output.DiscountAmount,
        TaxAmount = output.TaxAmount,
        TotalAmount = output.TotalAmount,
        PaidAmount = output.PaidAmount,
        OutstandingAmount = output.OutstandingAmount,
        Status = output.Status.ToString(),
        LinkedVoucherId = output.LinkedVoucherId is { } linkedvoucherid ? FormatId(linkedvoucherid) : null,
        CancellationVoucherId = output.CancellationVoucherId is { } cancellationvoucherid ? FormatId(cancellationvoucherid) : null,
        Notes = output.Notes,
        CreatedAt = output.CreatedAt,
        CreatedBy = FormatId(output.CreatedBy),
        UpdatedAt = output.UpdatedAt,
        UpdatedBy = output.UpdatedBy is { } updatedby ? FormatId(updatedby) : null,
        ConcurrencyVersion = FormatId(output.ConcurrencyVersion),
        Items = output.Items.Select(ToWire).ToArray()
    };

    public static ItemView ToWire(App.ItemView output) => new()
    {
        Id = FormatId(output.Id),
        ItemCode = output.ItemCode,
        Description = output.Description,
        Quantity = output.Quantity,
        UnitPrice = output.UnitPrice,
        DiscountAmount = output.DiscountAmount,
        TaxRate = output.TaxRate,
        TaxAmount = output.TaxAmount,
        LineTotal = output.LineTotal,
        AccountId = FormatId(output.AccountId)
    };

    public static PagedInvoiceView ToWire(App.PagedInvoiceView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static PaymentView ToWire(App.PaymentView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        PaymentNumber = output.PaymentNumber,
        InvoiceId = FormatId(output.InvoiceId),
        PaymentDate = FormatDate(output.PaymentDate),
        Amount = output.Amount,
        PaymentMethod = output.PaymentMethod.ToString(),
        ReferenceNumber = output.ReferenceNumber,
        BankOrCashAccountId = FormatId(output.BankOrCashAccountId),
        VoucherId = FormatId(output.VoucherId),
        Status = output.Status.ToString(),
        ReversalVoucherId = output.ReversalVoucherId is { } reversalvoucherid ? FormatId(reversalvoucherid) : null,
        ReversedOn = output.ReversedOn is { } reversedon ? FormatDate(reversedon) : null,
        CreatedAt = output.CreatedAt,
        CreatedBy = FormatId(output.CreatedBy)
    };

    public static PagedPaymentView ToWire(App.PagedPaymentView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static PartyView ToWire(App.PartyView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        Code = output.Code,
        Name = output.Name,
        Email = output.Email
    };

    public static PagedPartyView ToWire(App.PagedPartyView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static PeriodView ToWire(App.PeriodView output) => new()
    {
        Id = FormatId(output.Id),
        OrganizationId = FormatId(output.OrganizationId),
        Name = output.Name,
        StartDate = FormatDate(output.StartDate),
        EndDate = FormatDate(output.EndDate),
        IsClosed = output.IsClosed
    };

    public static PagedPeriodView ToWire(App.PagedPeriodView output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static BalanceSheetView ToWire(App.BalanceSheetView output) => new()
    {
        CurrencyCode = output.CurrencyCode,
        AsOfDate = FormatDate(output.AsOfDate),
        Assets = output.Assets,
        Liabilities = output.Liabilities,
        Equity = output.Equity,
        CurrentAndPriorUnclosedEarnings = output.CurrentAndPriorUnclosedEarnings,
        TotalLiabilitiesAndEquity = output.TotalLiabilitiesAndEquity,
        Lines = output.Lines.Select(ToWire).ToArray()
    };

    public static ProfitAndLossView ToWire(App.ProfitAndLossView output) => new()
    {
        CurrencyCode = output.CurrencyCode,
        From = FormatDate(output.From),
        To = FormatDate(output.To),
        Revenue = output.Revenue,
        Expenses = output.Expenses,
        NetIncome = output.NetIncome,
        Lines = output.Lines.Select(ToWire).ToArray()
    };

    public static AgingView ToWire(App.AgingView output) => new()
    {
        CurrencyCode = output.CurrencyCode,
        Lines = output.Lines.Select(ToWire).ToArray(),
        TotalOutstanding = output.TotalOutstanding
    };

    public static AgingLine ToWire(App.AgingLine output) => new()
    {
        InvoiceId = FormatId(output.InvoiceId),
        PartyId = FormatId(output.PartyId),
        InvoiceNumber = output.InvoiceNumber,
        DueDate = FormatDate(output.DueDate),
        Current = output.Current,
        Days1To30 = output.Days1To30,
        Days31To60 = output.Days31To60,
        Days61To90 = output.Days61To90,
        DaysOver90 = output.DaysOver90,
        Outstanding = output.Outstanding
    };

    public static StatementView ToWire(App.StatementView output) => new()
    {
        PartyId = FormatId(output.PartyId),
        CurrencyCode = output.CurrencyCode,
        OpeningBalance = output.OpeningBalance,
        ClosingBalance = output.ClosingBalance,
        Lines = ToWire(output.Lines)
    };

    public static PagedStatementLine ToWire(App.PagedStatementLine output) => new()
    {
        Items = output.Items.Select(ToWire).ToArray(),
        Page = output.Page,
        PageSize = output.PageSize,
        TotalCount = output.TotalCount
    };

    public static StatementLine ToWire(App.StatementLine output) => new()
    {
        Date = FormatDate(output.Date),
        InvoiceId = FormatId(output.InvoiceId),
        VoucherId = FormatId(output.VoucherId),
        DocumentNumber = output.DocumentNumber,
        EventType = output.EventType,
        Movement = output.Movement
    };

    private static string FormatId(Guid id) => id.ToString("D");
    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static Guid ParseId(string? id) => Guid.TryParseExact(id, "D", out var value) && value != Guid.Empty
        ? value : throw Invalid("IDs must be nonempty UUID strings.");
    private static DateOnly ParseDate(string? date) => DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out var value) && value != default
        ? value : throw Invalid("Accounting dates use yyyy-MM-dd.");
    private static T ParseEnum<T>(string? text) where T : struct, Enum
    {
        if (text is not null && Enum.GetNames<T>().Contains(text, StringComparer.Ordinal) && Enum.TryParse<T>(text, out var value))
            return value;
        throw Invalid($"Invalid {typeof(T).Name}.");
    }

    private static AccountingException Invalid(string message) => new("VALIDATION_ERROR", message);
}
