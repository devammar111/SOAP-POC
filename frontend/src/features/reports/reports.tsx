"use client";
import { useState } from "react";
import Link from "next/link";
import { Download, Printer } from "lucide-react";
import { PageTitle, Filters, asRow } from "@/features/records/workspace";
import { DataTable, Value, type Row } from "@/components/tables/data-table";
import { Empty, ErrorState, Skeleton } from "@/components/shared/states";
import { Pagination } from "@/components/tables/pagination";
import { Button } from "@/components/ui/button";
import { request, useAccounting, useSession } from "@/providers/accounting";
import { label, yearRange, today, csvCell } from "@/lib/utils";
import { hasPermission } from "@/lib/auth/permissions";
import { operations, shapes } from "@/lib/soap/registry";
import type { Operation } from "@/lib/soap/generated/contracts";
import Decimal from "decimal.js";

const ledgerColumns = [
  "TransactionDate",
  "VoucherType",
  "ReferenceNumber",
  "Description",
  "DebitAmount",
  "CreditAmount",
  "VoucherId",
];
const array = (value: unknown): Row[] => (Array.isArray(value) ? value.map(asRow) : []);
function dataParts(data: Row) {
  const component = Array.isArray(data.Lines)
    ? data.Lines
    : Array.isArray(data.Items)
      ? data.Items
      : (asRow(data.Entries).Items ?? asRow(data.Lines).Items);
  return {
    rows: array(component),
    balances: array(data.Balances),
    metadata: asRow(data.Entries ?? (Array.isArray(data.Lines) ? data : data.Lines)),
  };
}
function saveCsv(title: string, fields: string[], rows: Row[]) {
  const output = [
    fields.map((field) => csvCell(label(field))).join(","),
    ...rows.map((row) => fields.map((field) => csvCell(row[field])).join(",")),
  ].join("\r\n");
  const url = URL.createObjectURL(new Blob(["\uFEFF", output], { type: "text/csv;charset=utf-8" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = title.toLowerCase().replaceAll(" ", "-") + ".csv";
  link.click();
  URL.revokeObjectURL(url);
}
export function Reports({
  title,
  operation,
  slug,
  accountId,
}: {
  title: string;
  operation: Operation;
  slug: string;
  accountId?: string;
}) {
  const { user, csrf } = useSession();
  const fields = shapes[operations[operation].input].fields;
  const has = (name: string) => fields.some((field) => field.name === name);
  const paged = has("Page"),
    requiredParty = slug.endsWith("statement");
  const initial = (): Row => ({
    ...Object.fromEntries(
      fields
        .filter((f) => f.name === "From" || f.name === "To")
        .map((f) => [f.name, yearRange()[f.name as "From" | "To"]]),
    ),
    ...(has("Date") ? { Date: today() } : {}),
    ...(accountId ? { AccountId: accountId } : {}),
  });
  const [filters, setFilters] = useState<Row>(initial),
    [page, setPage] = useState(1),
    [showFilters, setShowFilters] = useState(true);
  const [exporting, setExporting] = useState(false),
    [error, setError] = useState<unknown>();
  const ledger = operation === "GetGeneralLedgerReport" || operation === "GetReportGeneralLedger";
  const permitted = hasPermission(user, operations[operation].permission);
  const args = { ...filters, ...(paged ? { Page: page, PageSize: 20 } : {}) };
  const query = useAccounting(
    operation,
    args,
    permitted && (!requiredParty || Boolean(filters.PartyId)),
  );
  const periods = useAccounting(
    "GetAccountingPeriods",
    { Page: 1, PageSize: 100 },
    hasPermission(user, "AccountingPeriods.Read"),
  );
  const [period, setPeriod] = useState("");
  const data = asRow(query.data),
    { rows, balances, metadata } = dataParts(data);
  const columns = ledger
    ? ledgerColumns
    : Object.keys(rows[0] ?? {}).filter((key) => !["Id", "OrganizationId"].includes(key));
  const summary = Object.keys(data).filter(
    (key) =>
      ![
        "AccountId",
        "PartyId",
        "CurrencyCode",
        "From",
        "To",
        "AsOfDate",
        "Date",
        "Page",
        "PageSize",
        "TotalCount",
      ].includes(key) && typeof data[key] !== "object",
  );
  const splitBalance = slug === "balance-sheet";
  const reconciled =
    slug === "trial-balance" && data.TotalDebit != null
      ? new Decimal(String(data.TotalDebit)).eq(String(data.TotalCredit))
      : splitBalance && data.Assets != null
        ? new Decimal(String(data.Assets)).eq(String(data.TotalLiabilitiesAndEquity))
        : undefined;
  const currency = String(data.CurrencyCode ?? "PKR");
  async function exportReport() {
    setExporting(true);
    setError(undefined);
    try {
      if (!paged) {
        saveCsv(title, columns, rows);
        return;
      }
      const all: Row[] = [];
      for (let next = 1; next <= 100000; next++) {
        const result = asRow(
          await request("/api/accounting/" + operation, { ...filters, Page: next, PageSize: 200 }, csrf),
        );
        const batch = dataParts(result);
        all.push(...batch.rows);
        if (!batch.rows.length || all.length >= Number(batch.metadata.TotalCount ?? 0)) break;
      }
      saveCsv(title, columns, all);
    } catch (error) {
      setError(error);
    } finally {
      setExporting(false);
    }
  }
  if (!permitted)
    return (
      <section className="page">
        <PageTitle title="Access denied" />
        <Empty>Your role cannot view this report.</Empty>
      </section>
    );
  return (
    <section className="page">
      <PageTitle
        title={title}
        actions={
          <>
            <Button
              variant="outline"
              onClick={() => setShowFilters(!showFilters)}
              aria-expanded={showFilters}
            >
              Filters
            </Button>
            {hasPermission(user, "Reports.Export") && (
              <Button
                variant="outline"
                disabled={exporting || !rows.length}
                onClick={() => void exportReport()}
              >
                <Download size={16} /> {exporting ? "Exporting…" : "CSV"}
              </Button>
            )}
            <Button onClick={() => window.print()} variant="outline">
              <Printer size={16} /> Print / PDF
            </Button>
          </>
        }
      />
      {showFilters && (
        <section className="panel report-filters">
          <Filters
            operation={operation}
            names={fields.map((f) => f.name).filter((name) => !["Page", "PageSize"].includes(name))}
            values={filters}
            kind={slug}
            onChange={(name, value) => {
              setFilters((current) => ({ ...current, [name]: value }));
              setPage(1);
              setPeriod("");
            }}
          />
          {Boolean(periods.data?.Items.length) && (
            <div className="control period-filter">
              <label htmlFor="report-period">Accounting period</label>
              <select
                id="report-period"
                value={period}
                onChange={(e) => {
                  setPeriod(e.target.value);
                  const selected = periods.data?.Items.find((p) => p.Id === e.target.value);
                  if (selected) {
                    setFilters((current) => ({
                      ...current,
                      ...(has("Date")
                        ? { Date: selected.EndDate }
                        : { From: selected.StartDate, To: selected.EndDate }),
                    }));
                    setPage(1);
                  }
                }}
              >
                <option value="">Custom dates</option>
                {periods.data?.Items.map((p) => (
                  <option key={p.Id} value={p.Id}>
                    {p.Name}
                  </option>
                ))}
              </select>
            </div>
          )}
        </section>
      )}
      {Boolean(error) && <ErrorState error={error} />}
      {requiredParty && !filters.PartyId ? (
        <Empty>Select a customer or supplier to view the statement.</Empty>
      ) : query.isPending ? (
        <Skeleton />
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <>
          {summary.length > 0 && (
            <div className="metric-grid">
              {summary.map((field) => (
                <article className="metric" key={field}>
                  <span>{label(field)}</span>
                  <strong>
                    <Value field={field} value={data[field]} currency={currency} />
                  </strong>
                </article>
              ))}
            </div>
          )}
          {reconciled !== undefined && (
            <p className={reconciled ? "status paid" : "status rejected"}>
              {reconciled ? "Balanced" : "Out of balance"}
            </p>
          )}
          {balances.length > 0 && (
            <section className="panel">
              <h2>Account balances</h2>
              <DataTable
                rows={balances}
                keyField="AccountId"
                fields={["AccountId", "OpeningBalance", "PeriodDebit", "PeriodCredit", "ClosingBalance"]}
              />
            </section>
          )}
          <section className="panel">
            {splitBalance ? (
              ["Asset", "Liability", "Equity"].map((section) => (
                <div className="detail-block" key={section}>
                  <h2>
                    {section === "Equity"
                      ? "Equity"
                      : section === "Liability"
                        ? "Liabilities"
                        : "Assets"}
                  </h2>
                  <DataTable
                    rows={rows.filter((row) => row.AccountType === section)}
                    keyField="AccountId"
                    fields={columns}
                  />
                </div>
              ))
            ) : (
              <DataTable
                rows={rows}
                fields={columns}
                keyField={slug.includes("trial") ? "AccountId" : "Id"}
                link={
                  ledger && hasPermission(user, "Vouchers.Read")
                    ? (row) => "/vouchers/" + row.VoucherId
                    : undefined
                }
              />
            )}
            {paged && (
              <Pagination
                page={page}
                size={20}
                total={Number(metadata.TotalCount ?? 0)}
                change={setPage}
              />
            )}
          </section>
        </>
      )}
      {ledger && accountId && <Link href={"/accounts/" + accountId}>Account details</Link>}
    </section>
  );
}
