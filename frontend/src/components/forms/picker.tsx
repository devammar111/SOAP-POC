"use client";
import { useState } from "react";
import { useAccounting } from "@/providers/accounting";
import { money } from "@/lib/utils";
import type { Field } from "@/lib/soap/registry";
export const pickerNames: Record<string, string> = {
  PartyId: "Customer or supplier",
  AccountId: "Account",
  ParentAccountId: "Parent account",
  BankOrCashAccountId: "Cash or bank account",
  InvoiceId: "Invoice",
  PeriodId: "Accounting period",
};
export function Picker({
  field,
  id,
  change,
  kind,
  exclude,
}: {
  field: Field;
  id: string;
  change: (id: string | null) => void;
  kind?: string;
  exclude?: string;
}) {
  const [search, setSearch] = useState("");
  const account = ["AccountId", "ParentAccountId", "BankOrCashAccountId"].includes(field.name),
    parent = field.name === "ParentAccountId";
  const bank = field.name === "BankOrCashAccountId",
    invoice = field.name === "InvoiceId",
    period = field.name === "PeriodId";
  const party = useAccounting(
    kind === "Purchase" || kind === "supplier-statement" ? "GetSuppliers" : "GetCustomers",
    { Page: 1, PageSize: 60, Search: search },
    !account && !invoice && !period,
  );
  const accounts = useAccounting(
    "GetAccounts",
    {
      Page: 1,
      PageSize: 80,
      Search: search,
      SortBy: "AccountCode",
      Descending: false,
      IsActive: parent ? null : true,
    },
    account,
  );
  const invoices = useAccounting(
    "GetOutstandingInvoices",
    { Page: 1, PageSize: 120, InvoiceType: ["Sales", "Purchase"].includes(kind ?? "") ? kind : null },
    invoice,
  );
  const mappings = useAccounting("GetAccountMappings", {}, bank);
  const periods = useAccounting(
    "GetAccountingPeriods",
    { Page: 1, PageSize: 100, Search: search },
    period,
  );
  const mapped = mappings.data
    ?.filter((x) => ["Cash", "Bank"].includes(x.MappingType))
    .map((x) => x.AccountId);
  const choices = account
    ? (accounts.data?.Items ?? [])
        .filter(
          (row) =>
            row.Id !== exclude &&
            (parent ? !row.IsPostingAccount : row.IsPostingAccount) &&
            (!bank || mapped?.includes(row.Id)),
        )
        .map((row) => [row.Id, row.AccountCode + " · " + row.AccountName])
    : invoice
      ? (invoices.data?.Items ?? [])
          .filter((row) => row.InvoiceNumber.toLowerCase().includes(search.toLowerCase()))
          .map((row) => [
            row.Id,
            row.InvoiceNumber + " · " + money(row.OutstandingAmount, row.CurrencyCode),
          ])
      : period
        ? (periods.data?.Items ?? []).map((row) => [row.Id, row.Name])
        : (party.data?.Items ?? []).map((row) => [row.Id, row.Code + " · " + row.Name]);
  const query = account ? accounts : invoice ? invoices : period ? periods : party;
  const name = pickerNames[field.name];
  return (
    <div className="picker">
      <input
        aria-label={"Search " + name.toLowerCase()}
        placeholder="Search…"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      <select
        aria-label={name}
        value={id}
        onChange={(e) => change(e.target.value || (field.cs.endsWith("?") ? null : ""))}
      >
        <option value="">{query.isLoading ? "Loading…" : "Select " + name.toLowerCase()}</option>
        {id && !choices.some((row) => row[0] === id) && <option value={id}>Selected record</option>}
        {choices.map(([id, name]) => (
          <option key={id} value={id}>
            {name}
          </option>
        ))}
      </select>
      {query.error && <small role="alert">Unable to load choices.</small>}
    </div>
  );
}
