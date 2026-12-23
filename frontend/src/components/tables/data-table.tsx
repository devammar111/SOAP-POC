"use client";
import Link from "next/link";
import { getCoreRowModel, useReactTable, flexRender, type ColumnDef } from "@tanstack/react-table";
import { Empty } from "@/components/shared/states";
import { label, money } from "@/lib/utils";
export type Row = Record<string, unknown>;
const statuses = new Set([
  "Posted",
  "Issued",
  "Paid",
  "PartiallyPaid",
  "Draft",
  "Approved",
  "PendingApproval",
  "Rejected",
  "Cancelled",
  "Reversed",
]);
export function Value({
  field,
  value,
  currency = "PKR",
}: {
  field: string;
  value: unknown;
  currency?: string;
}) {
  if (value === null || value === undefined || value === "") return <span className="muted">—</span>;
  if (field === "Status" && statuses.has(String(value)))
    return <span className={"status " + String(value).toLowerCase()}>{label(String(value))}</span>;
  if (typeof value === "boolean")
    return (
      <span className={value ? "status paid" : "status draft"}>
        {field === "IsClosed"
          ? value
            ? "Closed"
            : "Open"
          : field === "IsActive"
            ? value
              ? "Active"
              : "Inactive"
            : value
              ? "Yes"
              : "No"}
      </span>
    );
  if (Array.isArray(value)) return <span>{value.map(String).join(", ")}</span>;
  if (typeof value === "string" && /At$/.test(field) && /^\d{4}-\d{2}-\d{2}T/.test(value))
    return (
      <time dateTime={value}>
        {new Intl.DateTimeFormat(undefined, {
          dateStyle: "medium",
          timeStyle: "short",
          timeZone: "Asia/Karachi",
        }).format(new Date(value))}
      </time>
    );
  if (
    typeof value === "string" &&
    /^-?\d+(\.\d+)?$/.test(value) &&
    /(Debit|Credit|Balance|Amount|Total|Revenue|Expenses|Tax|Assets|Liabilities|Equity|Income|Outstanding|Earnings|Movement|Price|Current|Days)/.test(
      field,
    ) &&
    field !== "TaxRate"
  )
    return <span className="number">{money(value, currency)}</span>;
  if (typeof value === "object") return <span>—</span>;
  return <span>{String(value)}</span>;
}
export function DataTable({
  rows,
  fields,
  link,
  keyField = "Id",
  action,
  currency,
}: {
  rows: Row[];
  fields: string[];
  link?: (row: Row) => string;
  keyField?: string;
  action?: (row: Row) => React.ReactNode;
  currency?: string;
}) {
  const columns: ColumnDef<Row>[] = [
    ...fields.map((field, index): ColumnDef<Row> => ({
      id: field,
      header: label(field),
      accessorFn: (row) => row[field],
      cell: ({ row }) => {
        const output = <Value field={field} value={row.original[field]} currency={currency} />;
        return index === 0 && link ? (
          <Link className="record-link" href={link(row.original)}>
            {output}
          </Link>
        ) : (
          output
        );
      },
    })),
    ...(action
      ? [
          {
            id: "actions",
            header: "Actions",
            cell: ({ row }: { row: { original: Row } }) => action(row.original),
          },
        ]
      : []),
  ];
  // TanStack Table supplies an imperative table instance with its own render lifecycle.
  // eslint-disable-next-line react-hooks/incompatible-library
  const table = useReactTable({
    data: rows,
    columns,
    getCoreRowModel: getCoreRowModel(),
    getRowId: (row, index) => String(row[keyField] ?? index),
  });
  if (!rows.length) return <Empty />;
  return (
    <div className="table-scroll">
      <table>
        <thead>
          {table.getHeaderGroups().map((group) => (
            <tr key={group.id}>
              {group.headers.map((h) => (
                <th key={h.id} scope="col">
                  {flexRender(h.column.columnDef.header, h.getContext())}
                </th>
              ))}
            </tr>
          ))}
        </thead>
        <tbody>
          {table.getRowModel().rows.map((row) => (
            <tr key={row.id}>
              {row.getVisibleCells().map((cell) => (
                <td key={cell.id}>{flexRender(cell.column.columnDef.cell, cell.getContext())}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
