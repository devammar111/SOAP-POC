using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Accounting.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AccountingDbContext))]
[Migration("20261201110500_FinancialIntegrity")]
public sealed class FinancialIntegrity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE FUNCTION accounting.prevent_change() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'Append-only accounting record' USING ERRCODE = '23514';
            END
            $$;

            CREATE TRIGGER ledger_append_only BEFORE UPDATE OR DELETE ON accounting."LedgerEntries"
                FOR EACH ROW EXECUTE FUNCTION accounting.prevent_change();
            CREATE TRIGGER audit_append_only BEFORE UPDATE OR DELETE ON audit."AuditLogs"
                FOR EACH ROW EXECUTE FUNCTION accounting.prevent_change();

            CREATE FUNCTION accounting.protect_voucher() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    IF OLD."Status" <> 0 THEN
                        RAISE EXCEPTION 'Only draft vouchers may be deleted' USING ERRCODE = '23514';
                    END IF;
                    RETURN OLD;
                END IF;
                IF OLD."Status" IN (3, 5) AND NOT (
                    OLD."Status" = 3 AND NEW."Status" = 5
                    AND to_jsonb(OLD) - ARRAY['Status','UpdatedAt','UpdatedBy','ConcurrencyVersion']
                      = to_jsonb(NEW) - ARRAY['Status','UpdatedAt','UpdatedBy','ConcurrencyVersion']
                ) THEN
                    RAISE EXCEPTION 'Posted voucher contents are immutable' USING ERRCODE = '23514';
                END IF;
                RETURN NEW;
            END
            $$;

            CREATE TRIGGER voucher_immutable BEFORE UPDATE OR DELETE ON accounting."Vouchers"
                FOR EACH ROW EXECUTE FUNCTION accounting.protect_voucher();

            CREATE FUNCTION accounting.protect_voucher_line() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF EXISTS (SELECT 1 FROM accounting."Vouchers" v
                    WHERE v."Id" = OLD."VoucherId" AND v."OrganizationId" = OLD."OrganizationId" AND v."Status" <> 0)
                THEN
                    RAISE EXCEPTION 'Only draft voucher entries may be changed' USING ERRCODE = '23514';
                END IF;
                IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
                RETURN NEW;
            END
            $$;

            CREATE TRIGGER voucher_line_immutable BEFORE UPDATE OR DELETE ON accounting."VoucherEntries"
                FOR EACH ROW EXECUTE FUNCTION accounting.protect_voucher_line();

            CREATE FUNCTION accounting.verify_posting() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE
                voucher accounting."Vouchers"%ROWTYPE;
                line_count bigint;
                debits numeric;
                credits numeric;
            BEGIN
                SELECT * INTO voucher FROM accounting."Vouchers" v
                    WHERE v."Id" = NEW."Id" AND v."OrganizationId" = NEW."OrganizationId";
                IF NOT FOUND OR voucher."Status" NOT IN (3, 5) THEN RETURN NULL; END IF;

                SELECT count(*), coalesce(sum(e."DebitAmount"),0), coalesce(sum(e."CreditAmount"),0)
                    INTO line_count, debits, credits FROM accounting."VoucherEntries" e
                    WHERE e."OrganizationId" = voucher."OrganizationId" AND e."VoucherId" = voucher."Id";
                IF debits <> credits OR debits <> voucher."TotalDebit" OR credits <> voucher."TotalCredit" OR line_count < 2
                    OR line_count <> (SELECT count(*) FROM accounting."LedgerEntries" l
                        WHERE l."OrganizationId" = voucher."OrganizationId" AND l."VoucherId" = voucher."Id")
                    OR (voucher."Status" = 5 AND NOT EXISTS (SELECT 1 FROM accounting."Vouchers" r
                        WHERE r."OrganizationId" = voucher."OrganizationId" AND r."ReversalOfVoucherId" = voucher."Id" AND r."Status" = 3))
                THEN
                    RAISE EXCEPTION 'Posted voucher requires complete balanced ledger entries' USING ERRCODE = '23514';
                END IF;
                RETURN NULL;
            END
            $$;

            CREATE CONSTRAINT TRIGGER voucher_posting_complete AFTER INSERT OR UPDATE ON accounting."Vouchers"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION accounting.verify_posting();

            CREATE FUNCTION accounting.verify_ledger_line() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM accounting."VoucherEntries" e JOIN accounting."Vouchers" v
                        ON v."OrganizationId" = e."OrganizationId" AND v."Id" = e."VoucherId"
                    WHERE e."OrganizationId" = NEW."OrganizationId" AND e."Id" = NEW."VoucherEntryId"
                        AND v."Status" IN (3, 5) AND e."DebitAmount" = NEW."DebitAmount"
                        AND e."CreditAmount" = NEW."CreditAmount" AND v."VoucherType" = NEW."VoucherType"
                        AND v."VoucherDate" = NEW."TransactionDate" AND v."CurrencyCode" = NEW."CurrencyCode"
                ) THEN
                    RAISE EXCEPTION 'Ledger entry must reflect a posted voucher line' USING ERRCODE = '23514';
                END IF;
                RETURN NULL;
            END
            $$;

            CREATE CONSTRAINT TRIGGER ledger_line_matches_voucher AFTER INSERT ON accounting."LedgerEntries"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION accounting.verify_ledger_line();

            CREATE FUNCTION accounting.verify_new_voucher_line() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF EXISTS (SELECT 1 FROM accounting."Vouchers" v
                    WHERE v."Id" = NEW."VoucherId" AND v."OrganizationId" = NEW."OrganizationId" AND v."Status" IN (3, 5)
                    AND (v."TotalDebit" <> (SELECT sum(e."DebitAmount") FROM accounting."VoucherEntries" e
                        WHERE e."VoucherId" = v."Id" AND e."OrganizationId" = v."OrganizationId")
                    OR v."TotalCredit" <> (SELECT sum(e."CreditAmount") FROM accounting."VoucherEntries" e
                        WHERE e."VoucherId" = v."Id" AND e."OrganizationId" = v."OrganizationId"))
                ) THEN
                    RAISE EXCEPTION 'Cannot append entries to a posted voucher' USING ERRCODE = '23514';
                END IF;
                RETURN NULL;
            END
            $$;

            CREATE CONSTRAINT TRIGGER voucher_new_line AFTER INSERT ON accounting."VoucherEntries"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION accounting.verify_new_voucher_line();

            CREATE FUNCTION accounting.protect_invoice() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    IF OLD."Status" <> 0 THEN
                        RAISE EXCEPTION 'Only draft invoices may be deleted' USING ERRCODE = '23514';
                    END IF;
                    RETURN OLD;
                END IF;
                IF OLD."LinkedVoucherId" IS NOT NULL AND
                    to_jsonb(OLD) - ARRAY['Status','UpdatedAt','UpdatedBy','ConcurrencyVersion','PaidAmount',
                        'OutstandingAmount','CancelledOn','CancellationVoucherId']
                    <> to_jsonb(NEW) - ARRAY['Status','UpdatedAt','UpdatedBy','ConcurrencyVersion','PaidAmount',
                        'OutstandingAmount','CancelledOn','CancellationVoucherId']
                THEN
                    RAISE EXCEPTION 'Issued invoice contents are immutable' USING ERRCODE = '23514';
                END IF;
                RETURN NEW;
            END
            $$;

            CREATE TRIGGER invoice_immutable BEFORE UPDATE OR DELETE ON accounting."Invoices"
                FOR EACH ROW EXECUTE FUNCTION accounting.protect_invoice();

            CREATE FUNCTION accounting.protect_invoice_line() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE
                line accounting."InvoiceItems"%ROWTYPE;
            BEGIN
                IF TG_OP = 'INSERT' THEN line := NEW; ELSE line := OLD; END IF;
                IF EXISTS (SELECT 1 FROM accounting."Invoices" i
                    WHERE i."Id" = line."InvoiceId" AND i."OrganizationId" = line."OrganizationId" AND i."Status" <> 0)
                THEN
                    RAISE EXCEPTION 'Only draft invoice items may be changed' USING ERRCODE = '23514';
                END IF;
                IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
                RETURN NEW;
            END
            $$;

            CREATE TRIGGER invoice_line_immutable BEFORE INSERT OR UPDATE OR DELETE ON accounting."InvoiceItems"
                FOR EACH ROW EXECUTE FUNCTION accounting.protect_invoice_line();

            CREATE FUNCTION accounting.protect_payment() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF TG_OP <> 'UPDATE' OR OLD."Status" <> 0 OR NEW."Status" <> 1 OR NEW."ReversalVoucherId" IS NULL
                    OR NEW."ReversedOn" IS NULL OR NEW."ReversedOn" < OLD."PaymentDate"
                    OR to_jsonb(OLD) - ARRAY['Status','ReversalVoucherId','ReversedOn']
                       <> to_jsonb(NEW) - ARRAY['Status','ReversalVoucherId','ReversedOn']
                THEN
                    RAISE EXCEPTION 'Posted payments may only be reversed' USING ERRCODE = '23514';
                END IF;
                RETURN NEW;
            END
            $$;

            CREATE TRIGGER payment_immutable BEFORE UPDATE OR DELETE ON accounting."Payments"
                FOR EACH ROW EXECUTE FUNCTION accounting.protect_payment();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER payment_immutable ON accounting."Payments";
            DROP TRIGGER invoice_line_immutable ON accounting."InvoiceItems";
            DROP TRIGGER invoice_immutable ON accounting."Invoices";
            DROP TRIGGER voucher_new_line ON accounting."VoucherEntries";
            DROP TRIGGER ledger_line_matches_voucher ON accounting."LedgerEntries";
            DROP TRIGGER voucher_posting_complete ON accounting."Vouchers";
            DROP TRIGGER voucher_line_immutable ON accounting."VoucherEntries";
            DROP TRIGGER voucher_immutable ON accounting."Vouchers";
            DROP TRIGGER audit_append_only ON audit."AuditLogs";
            DROP TRIGGER ledger_append_only ON accounting."LedgerEntries";
            DROP FUNCTION accounting.protect_payment();
            DROP FUNCTION accounting.protect_invoice_line();
            DROP FUNCTION accounting.protect_invoice();
            DROP FUNCTION accounting.verify_new_voucher_line();
            DROP FUNCTION accounting.verify_ledger_line();
            DROP FUNCTION accounting.verify_posting();
            DROP FUNCTION accounting.protect_voucher_line();
            DROP FUNCTION accounting.protect_voucher();
            DROP FUNCTION accounting.prevent_change();
            """);
    }
}
