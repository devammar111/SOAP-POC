"use client";
import { useState } from "react";
import Link from "next/link";
import { Activity, Landmark, ReceiptText, WalletCards, ArrowUpRight } from "lucide-react";
import {
  BarChart,
  Bar,
  CartesianGrid,
  ResponsiveContainer,
  XAxis,
  YAxis,
  Tooltip,
  Legend,
} from "recharts";
import { useQueries } from "@tanstack/react-query";
import { eachMonthOfInterval, endOfMonth, format, parseISO } from "date-fns";
import { useAccounting, useSession, queryKey, request } from "@/providers/accounting";
import { hasPermission } from "@/lib/auth/permissions";
import { money, yearRange, label } from "@/lib/utils";
import { PageTitle } from "@/features/records/workspace";
import { DataTable } from "@/components/tables/data-table";
import { ErrorState, Skeleton } from "@/components/shared/states";
import { Button } from "@/components/ui/button";
import Decimal from "decimal.js";
import type { BalanceView, ProfitAndLossView, PagedInvoiceView } from "@/lib/soap/generated/contracts";
export function Dashboard() {
  const session = useSession(),
    user = session.user;
  const [interval, setInterval] = useState(yearRange),
    [period, setPeriod] = useState("");
  const readReports = hasPermission(user, "Reports.Read"),
    valid = Boolean(interval.From && interval.To && interval.From <= interval.To);
  const income = useAccounting("GetProfitAndLoss", interval, readReports && valid);
  const sheet = useAccounting("GetBalanceSheet", { Date: interval.To }, readReports && valid);
  const receivable = useAccounting(
    "GetAccountsReceivableAging",
    { Date: interval.To },
    readReports && valid,
  );
  const payable = useAccounting("GetAccountsPayableAging", { Date: interval.To }, readReports && valid);
  const periods = useAccounting(
    "GetAccountingPeriods",
    { Page: 1, PageSize: 100 },
    hasPermission(user, "AccountingPeriods.Read"),
  );
  const vouchers = useAccounting(
    "GetVouchers",
    { Page: 1, PageSize: 5, From: interval.From, To: interval.To },
    hasPermission(user, "Vouchers.Read") && valid,
  );
  const pending = useAccounting(
    "GetVouchers",
    { Page: 1, PageSize: 1, Status: "PendingApproval", ...interval },
    hasPermission(user, "Vouchers.Read") && valid,
  );
  const invoices = useAccounting(
    "GetInvoices",
    { Page: 1, PageSize: 5, ...interval },
    hasPermission(user, "Invoices.Read") && valid,
  );
  const outstanding = useAccounting(
    "GetOutstandingInvoices",
    { Page: 1, PageSize: 1, ...interval },
    hasPermission(user, "Invoices.Read") && valid,
  );
  const mappings = useAccounting(
    "GetAccountMappings",
    {},
    hasPermission(user, "Settings.Read") && hasPermission(user, "Ledger.Read") && valid,
  );
  const cash = useQueries({
    queries: (mappings.data ?? [])
      .filter((x) => x.MappingType === "Cash" || x.MappingType === "Bank")
      .map((mapping) => {
        const data = { AccountId: mapping.AccountId, ...interval };
        return {
          queryKey: queryKey(session, "GetAccountBalance", data),
          queryFn: () => request<BalanceView>("/api/accounting/GetAccountBalance", data, session.csrf),
        };
      }),
  });
  const combined =
    cash.length && cash.every((q) => q.data)
      ? cash.reduce((sum, q) => sum.plus(q.data!.ClosingBalance), new Decimal(0)).toString()
      : undefined;
  const chartMonths = valid
    ? eachMonthOfInterval({ start: parseISO(interval.From), end: parseISO(interval.To) }).slice(-12)
    : [];
  const monthly = useQueries({
    queries: chartMonths.map((month) => {
      const From = format(month, "yyyy-MM-dd"),
        To = format(endOfMonth(month), "yyyy-MM-dd");
      const data = {
        From: From < interval.From ? interval.From : From,
        To: To > interval.To ? interval.To : To,
      };
      return {
        queryKey: queryKey(session, "GetProfitAndLoss", data),
        enabled: readReports,
        queryFn: () =>
          request<ProfitAndLossView>("/api/accounting/GetProfitAndLoss", data, session.csrf),
      };
    }),
  });
  const points = monthly.flatMap((q, i) =>
    q.data
      ? [
          {
            month: format(chartMonths[i], "MMM yy"),
            Revenue: Number(q.data.Revenue),
            Expenses: Number(q.data.Expenses),
            Net: Number(q.data.NetIncome),
          },
        ]
      : [],
  );
  const statuses = ["Draft", "Approved", "Issued", "PartiallyPaid", "Paid", "Cancelled"];
  const statusCounts = useQueries({
    queries: statuses.map((Status) => {
      const data = { ...interval, Page: 1, PageSize: 1, Status };
      return {
        queryKey: queryKey(session, "GetInvoices", data),
        enabled: valid && hasPermission(user, "Invoices.Read"),
        queryFn: () => request<PagedInvoiceView>("/api/accounting/GetInvoices", data, session.csrf),
      };
    }),
  });
  const distribution = statusCounts.flatMap((q, index) =>
    q.data ? [{ label: label(statuses[index]), Total: q.data.TotalCount }] : [],
  );
  const workingCapital = [
    ...(receivable.data
      ? [{ label: "Receivables", Balance: Number(receivable.data.TotalOutstanding) }]
      : []),
    ...(payable.data ? [{ label: "Payables", Balance: Number(payable.data.TotalOutstanding) }] : []),
  ];
  const cashMovements = cash.flatMap((q, index) =>
    q.data
      ? [
          {
            label: (mappings.data ?? []).filter(
              (x) => x.MappingType === "Cash" || x.MappingType === "Bank",
            )[index].MappingType,
            Debit: Number(q.data.PeriodDebit),
            Credit: Number(q.data.PeriodCredit),
          },
        ]
      : [],
  );
  const expenses = (income.data?.Lines ?? [])
    .filter((line) => line.AccountType === "Expense")
    .map((line) => ({
      label: line.AccountName,
      Expenses: Number(new Decimal(line.PeriodDebit).minus(line.PeriodCredit)),
    }));
  const overdue = receivable.data?.Lines.filter((line) => line.DueDate < interval.To) ?? [];
  const currency = income.data?.CurrencyCode ?? "PKR";
  const cards = [
    { name: "Total revenue", value: income.data?.Revenue, icon: Activity },
    { name: "Total expenses", value: income.data?.Expenses, icon: ReceiptText },
    { name: "Net profit / loss", value: income.data?.NetIncome, icon: Activity },
    { name: "Cash and bank", value: combined, icon: WalletCards },
    { name: "Total assets", value: sheet.data?.Assets, icon: Landmark },
    { name: "Total liabilities", value: sheet.data?.Liabilities, icon: Landmark },
    { name: "Receivables", value: receivable.data?.TotalOutstanding, icon: ArrowUpRight },
    { name: "Payables", value: payable.data?.TotalOutstanding, icon: ArrowUpRight },
  ];
  return (
    <section className="page">
      <PageTitle
        title="Financial dashboard"
        subtitle="Review balances, activity, and pending work across this organization."
        actions={
          <>
            {hasPermission(user, "Accounts.Read") && (
              <Button asChild variant="outline">
                <Link href="/accounts">Chart of accounts</Link>
              </Button>
            )}
            {hasPermission(user, "Vouchers.Read") && (
              <Button asChild>
                <Link href="/vouchers">View vouchers</Link>
              </Button>
            )}
          </>
        }
      />
      <div className="panel date-bar">
        <div className="control">
          <label htmlFor="dashboard-start">From</label>
          <input
            id="dashboard-start"
            type="date"
            value={interval.From}
            onChange={(e) => {
              setPeriod("");
              setInterval({ ...interval, From: e.target.value });
            }}
          />
        </div>
        <div className="control">
          <label htmlFor="dashboard-end">To</label>
          <input
            id="dashboard-end"
            type="date"
            value={interval.To}
            onChange={(e) => {
              setPeriod("");
              setInterval({ ...interval, To: e.target.value });
            }}
          />
        </div>
        {Boolean(periods.data?.Items.length) && (
          <div className="control">
            <label htmlFor="dashboard-period">Accounting period</label>
            <select
              id="dashboard-period"
              value={period}
              onChange={(e) => {
                setPeriod(e.target.value);
                const selected = periods.data?.Items.find((p) => p.Id === e.target.value);
                if (selected) setInterval({ From: selected.StartDate, To: selected.EndDate });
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
      </div>
      {!valid && (
        <p className="form-error" role="alert">
          Choose a valid date range.
        </p>
      )}
      {valid && (
        <>
          <div className="metric-grid">
            {cards.map(({ name, value, icon: Icon }) => (
              <article className="metric" key={name}>
                <div>
                  <span>{name}</span>
                  <Icon size={18} />
                </div>
                <strong>{value === undefined ? "—" : money(value, currency)}</strong>
              </article>
            ))}
          </div>
          <div className="dashboard-columns">
            <section className="panel chart-panel">
              <div className="section-heading">
                <h2>Revenue and expenses</h2>
                <span className="muted">{currency}</span>
              </div>
              {monthly.some((q) => q.error) ? (
                <ErrorState error={monthly.find((q) => q.error)?.error} />
              ) : points.length ? (
                <div className="chart">
                  <ResponsiveContainer width="100%" height={264}>
                    <BarChart data={points} barGap={5}>
                      <CartesianGrid vertical={false} stroke="var(--line)" />
                      <XAxis dataKey="month" tickLine={false} axisLine={false} />
                      <YAxis tickLine={false} axisLine={false} />
                      <Tooltip />
                      <Legend />
                      <Bar dataKey="Revenue" fill="var(--accent)" radius={[4, 4, 0, 0]} />
                      <Bar dataKey="Expenses" fill="var(--chart-secondary)" radius={[4, 4, 0, 0]} />
                      <Bar dataKey="Net" fill="var(--chart-net)" radius={[4, 4, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              ) : readReports ? (
                <Skeleton />
              ) : (
                <p className="notice">Report access is required for the chart.</p>
              )}
            </section>
            <section className="panel">
              <h2>Requires attention</h2>
              <div className="attention-row">
                <span>Pending voucher approvals</span>
                <strong>{pending.data?.TotalCount ?? "—"}</strong>
              </div>
              <div className="attention-row">
                <span>Outstanding invoices</span>
                <strong>{outstanding.data?.TotalCount ?? "—"}</strong>
              </div>
              {hasPermission(user, "Vouchers.Approve") && (
                <Link className="record-link" href="/vouchers/approvals">
                  Open approval queue
                </Link>
              )}
              {hasPermission(user, "Invoices.Read") && (
                <Link className="record-link block" href="/invoices/outstanding">
                  Open outstanding invoices
                </Link>
              )}
            </section>
          </div>
          <div className="dashboard-columns recent-columns">
            <Breakdown
              title="Cash and bank movements"
              data={cashMovements}
              series={["Debit", "Credit"]}
            />
            <Breakdown title="Receivables and payables" data={workingCapital} series={["Balance"]} />
            <Breakdown title="Invoice status" data={distribution} series={["Total"]} />
            <Breakdown title="Expenses by account" data={expenses} series={["Expenses"]} />
          </div>
          {readReports && (
            <section className="panel">
              <h2>Overdue receivables</h2>
              <DataTable
                rows={overdue.slice(0, 5).map((item) => ({ ...item }))}
                fields={["InvoiceNumber", "DueDate", "Outstanding"]}
                link={
                  hasPermission(user, "Invoices.Read")
                    ? (row) => "/invoices/" + row.InvoiceId
                    : undefined
                }
              />
            </section>
          )}
          {income.error && <ErrorState error={income.error} />}
          <div className="dashboard-columns recent-columns">
            {hasPermission(user, "Vouchers.Read") && (
              <section className="panel">
                <h2>Recent vouchers</h2>
                {vouchers.error ? (
                  <ErrorState error={vouchers.error} />
                ) : vouchers.isPending ? (
                  <Skeleton />
                ) : (
                  <DataTable
                    rows={(vouchers.data?.Items ?? []).map((x) => ({ ...x }))}
                    fields={["VoucherNumber", "VoucherDate", "TotalDebit", "Status"]}
                    link={(row) => "/vouchers/" + row.Id}
                  />
                )}
              </section>
            )}
            {hasPermission(user, "Invoices.Read") && (
              <section className="panel">
                <h2>Recent invoices</h2>
                {invoices.error ? (
                  <ErrorState error={invoices.error} />
                ) : invoices.isPending ? (
                  <Skeleton />
                ) : (
                  <DataTable
                    rows={(invoices.data?.Items ?? []).map((x) => ({ ...x }))}
                    fields={["InvoiceNumber", "InvoiceDate", "TotalAmount", "Status"]}
                    link={(row) => "/invoices/" + row.Id}
                  />
                )}
              </section>
            )}
          </div>
        </>
      )}
    </section>
  );
}

function Breakdown({
  title,
  data,
  series,
}: {
  title: string;
  data: Record<string, string | number>[];
  series: string[];
}) {
  return (
    <section className="panel">
      <h2>{title}</h2>
      {data.length ? (
        <div className="chart">
          <ResponsiveContainer width="100%" height={200}>
            <BarChart data={data}>
              <CartesianGrid vertical={false} stroke="var(--line)" />
              <XAxis dataKey="label" tickLine={false} />
              <YAxis tickLine={false} />
              <Tooltip />
              {series.length > 1 && <Legend />}
              {series.map((name, i) => (
                <Bar
                  key={name}
                  dataKey={name}
                  fill={i === 0 ? "var(--accent)" : "var(--chart-secondary)"}
                  radius={[4, 4, 0, 0]}
                />
              ))}
            </BarChart>
          </ResponsiveContainer>
        </div>
      ) : (
        <p className="notice">No data is available for this range.</p>
      )}
    </section>
  );
}
