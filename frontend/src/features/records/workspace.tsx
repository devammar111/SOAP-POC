"use client";
import { useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { Plus, Printer, RefreshCw, GitBranch, List, ArrowUpRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog } from "@/components/ui/dialog";
import { ContractForm, initialize } from "@/components/forms/contract-form";
import { Picker, pickerNames } from "@/components/forms/picker";
import { DataTable, Value, type Row } from "@/components/tables/data-table";
import { Pagination } from "@/components/tables/pagination";
import { Empty, ErrorState, Skeleton } from "@/components/shared/states";
import { useAccounting, useCommand, useSession } from "@/providers/accounting";
import { operations, shapes, enums } from "@/lib/soap/registry";
import type { Operation } from "@/lib/soap/generated/contracts";
import { hasPermission } from "@/lib/auth/permissions";
import { ApiError } from "@/lib/soap/errors";
import { label } from "@/lib/utils";
import type { Module } from "./catalog";

export function PageTitle({
  title,
  subtitle,
  actions,
}: {
  title: string;
  subtitle?: string;
  actions?: React.ReactNode;
}) {
  return (
    <header className="page-heading">
      <div>
        <h1>{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {actions && <div className="page-actions">{actions}</div>}
    </header>
  );
}
export const asRow = (value: unknown) =>
  value && typeof value === "object" && !Array.isArray(value) ? (value as Row) : {};
const rowsOf = (value: unknown): Row[] =>
  Array.isArray(value) ? value.map(asRow) : value && typeof value === "object" ? [asRow(value)] : [];
export function Filters({
  operation,
  names,
  values,
  onChange,
  kind,
}: {
  operation: Operation;
  names: string[];
  values: Row;
  onChange: (name: string, value: unknown) => void;
  kind?: string;
}) {
  const fields = shapes[operations[operation].input].fields;
  return (
    <div className="filters">
      {names.map((name) => {
        const field = fields.find((f) => f.name === name);
        if (!field) return null;
        const value = String(values[name] ?? ""),
          choices =
            name === "SortBy"
              ? ["AccountCode", "AccountName", "AccountType"]
              : enums[field.cs.replace("?", "")];
        return (
          <div className="control" key={name}>
            <label htmlFor={"filter-" + name}>{pickerNames[name] ?? label(name)}</label>
            {pickerNames[name] ? (
              <Picker field={field} id={value} change={(v) => onChange(name, v)} kind={kind} />
            ) : choices ? (
              <select
                id={"filter-" + name}
                value={value}
                onChange={(e) => onChange(name, e.target.value || null)}
              >
                <option value="">Any</option>
                {choices.map((item) => (
                  <option key={item} value={item}>
                    {label(item)}
                  </option>
                ))}
              </select>
            ) : field.type === "boolean" ? (
              <select
                id={"filter-" + name}
                value={value}
                onChange={(e) =>
                  onChange(name, e.target.value === "" ? null : e.target.value === "true")
                }
              >
                <option value="">Any</option>
                <option value="true">{name === "Descending" ? "Descending" : "Yes"}</option>
                <option value="false">{name === "Descending" ? "Ascending" : "No"}</option>
              </select>
            ) : (
              <input
                id={"filter-" + name}
                value={value}
                type={field.cs.startsWith("DateOnly") ? "date" : "search"}
                placeholder={name === "Search" ? "Search records…" : undefined}
                onChange={(e) => onChange(name, e.target.value || null)}
              />
            )}
          </div>
        );
      })}
    </div>
  );
}
type DialogState = {
  op: Operation;
  row?: Row;
  defaults?: Row;
  requestKey: string;
  title: string;
  confirm?: boolean;
  kind?: string;
};
const detailPath = (module: Module, row: Row) =>
  "/" +
  module.path.split("/")[1] +
  (module.path.startsWith("/settings/") ? "/" + module.path.split("/")[2] : "") +
  "/" +
  String(row[module.key ?? "Id"]);
const amountFields = (row: Row) =>
  Object.keys(row).filter(
    (key) =>
      !["Id", "OrganizationId", "Password", "AccessToken", "RefreshToken"].includes(key) &&
      typeof row[key] !== "object",
  );
function flow(module: Module, row: Row, userId: string): [string, Operation, boolean][] {
  const draft = row.Status === "Draft";
  if (module.path.startsWith("/vouchers")) {
    if (draft) return [["Submit for approval", "SubmitVoucherForApproval", true]];
    if (row.Status === "PendingApproval" && row.CreatedBy !== userId)
      return [
        ["Approve", "ApproveVoucher", true],
        ["Reject", "RejectVoucher", true],
      ];
    if (row.Status === "Approved") return [["Post voucher", "PostVoucher", true]];
    if (row.Status === "Posted" && !row.ReversalOfVoucherId)
      return [["Reverse voucher", "ReverseVoucher", false]];
  }
  if (module.path.startsWith("/invoices")) {
    const actions: [string, Operation, boolean][] = [];
    if (draft && row.CreatedBy !== userId) actions.push(["Approve", "ApproveInvoice", true]);
    if (row.Status === "Approved") actions.push(["Issue invoice", "IssueInvoice", true]);
    if (["Draft", "Approved", "Issued"].includes(String(row.Status)))
      actions.push(["Cancel invoice", "CancelInvoice", false]);
    if (["Issued", "PartiallyPaid"].includes(String(row.Status)))
      actions.push(["Record payment", "RecordPayment", false]);
    return actions;
  }
  if (module.path.startsWith("/payments") && row.Status === "Posted")
    return [["Reverse payment", "ReversePayment", false]];
  return [];
}
function Tree({
  rows,
  parent = null,
  visited = [],
}: {
  rows: Row[];
  parent: unknown;
  visited: unknown[];
}) {
  const branches = rows.filter(
    (row) => (row.ParentAccountId ?? null) === parent && !visited.includes(row.Id),
  );
  return (
    <ul className="tree">
      {branches.map((row) => (
        <li key={String(row.Id)}>
          <details open={parent === null}>
            <summary>
              <Link href={"/accounts/" + row.Id}>
                {String(row.AccountCode)} · {String(row.AccountName)}
              </Link>
            </summary>
            <Tree rows={rows} parent={row.Id} visited={[...visited, row.Id]} />
          </details>
        </li>
      ))}
    </ul>
  );
}
export function Records({ module, id, invoiceId }: { module: Module; id?: string; invoiceId?: string }) {
  const router = useRouter(),
    { user } = useSession(),
    command = useCommand();
  const [page, setPage] = useState(1),
    [filters, setFilters] = useState<Row>({}),
    [dialog, setDialog] = useState<DialogState | null>(null);
  const [tree, setTree] = useState(false);
  const allowed = (op: Operation | undefined) => op && hasPermission(user, operations[op].permission);
  const activeId = id ?? "";
  const listOp = invoiceId && module.list === "GetPayments" ? "GetPaymentsByInvoice" : module.list;
  const listShape = shapes[operations[listOp].input];
  const paged = listShape.fields.some((f) => f.name === "Page");
  const pageSize = tree ? 200 : 20;
  const queryingTree = tree ? { SortBy: "AccountCode", Descending: false } : filters;
  const list = useAccounting(
    listOp,
    {
      ...(paged ? { Page: page, PageSize: pageSize } : {}),
      ...(listOp === "GetAccounts" ? { Descending: false } : {}),
      ...queryingTree,
      ...module.fixed,
      ...(invoiceId ? { InvoiceId: invoiceId } : {}),
    },
    !activeId && Boolean(allowed(listOp)),
  );
  const detail = useAccounting(
    module.detail ?? module.list,
    { [module.keyField ?? "Id"]: activeId },
    Boolean(activeId && module.detail && allowed(module.detail)),
  );
  const result = asRow(list.data),
    detailRow = asRow(detail.data),
    items = Array.isArray(result.Items) ? rowsOf(result.Items) : rowsOf(list.data);
  const select = (
    op: Operation,
    title: string,
    row?: Row,
    confirm = false,
    defaults?: Row,
    kind?: string,
  ) => {
    command.reset();
    setDialog({ op, row, requestKey: crypto.randomUUID(), title, confirm, defaults, kind });
  };
  const onSubmit = async (op: Operation, data: Row) => {
    const saved = asRow(await command.mutateAsync({ op, data }));
    setDialog(null);
    if (op === module.remove && activeId) {
      router.push(module.path);
      return;
    }
    if (op === module.create && module.detail && saved[module.key ?? "Id"]) {
      router.push(detailPath(module, saved));
    }
    if (op === "RecordPayment" && saved.Id && module.list !== "GetPayments") {
      router.push("/payments/" + saved.Id);
    }
  };
  const statusEditable =
    !["GetVouchers", "GetInvoices", "GetOutstandingInvoices"].includes(module.list) ||
    detailRow.Status === "Draft";
  if (!allowed(listOp))
    return (
      <section className="page">
        <PageTitle title="Access denied" />
        <Empty>Your organization role cannot open this section.</Empty>
      </section>
    );
  const singular = module.title.replace(/s$/, "");
  const creationLabel = module.create === "RecordPayment" ? "Record payment" : "Create";
  const labelValue =
    detailRow.VoucherNumber ??
    detailRow.InvoiceNumber ??
    detailRow.PaymentNumber ??
    detailRow.AccountName ??
    detailRow.Name ??
    detailRow.Username ??
    detailRow.MappingType ??
    module.title;
  return (
    <section className="page">
      {activeId ? (
        <>
          <Link className="muted back-link" href={module.path}>
            {module.title}
          </Link>
          <PageTitle
            title={String(labelValue)}
            actions={
              <>
                <Button variant="outline" onClick={() => window.print()}>
                  <Printer size={16} /> Print
                </Button>
                {detail.data &&
                  allowed(module.update) &&
                  statusEditable &&
                  (!module.update?.includes("User") || detailRow.UserId !== user.UserId) && (
                    <Button
                      variant="outline"
                      onClick={() => select(module.update!, "Edit " + singular, detailRow)}
                    >
                      Edit
                    </Button>
                  )}
                {detail.data &&
                  allowed(module.remove) &&
                  statusEditable &&
                  detailRow.UserId !== user.UserId && (
                    <Button
                      variant="danger"
                      onClick={() => select(module.remove!, "Delete record", detailRow, true)}
                    >
                      Delete
                    </Button>
                  )}
              </>
            }
          />
        </>
      ) : (
        <PageTitle
          title={module.title}
          subtitle={invoiceId ? "Payments for the selected invoice" : module.description}
          actions={
            <>
              {module.path === "/accounts" && (
                <Button
                  variant="outline"
                  onClick={() => {
                    setTree(!tree);
                    setPage(1);
                  }}
                >
                  {tree ? <List size={16} /> : <GitBranch size={16} />}{" "}
                  {tree ? "List view" : "Account tree"}
                </Button>
              )}
              {allowed(module.create) && module.create !== "RecordPayment" && (
                <Button
                  onClick={() =>
                    select(module.create!, creationLabel, undefined, false, {
                      ...module.formDefaults,
                      ...(invoiceId ? { InvoiceId: invoiceId } : {}),
                    })
                  }
                >
                  <Plus size={17} /> {creationLabel}
                </Button>
              )}
              {module.create === "RecordPayment" &&
                allowed("RecordPayment") &&
                (invoiceId ? (
                  <Button
                    onClick={() =>
                      select("RecordPayment", "Record payment", undefined, false, {
                        InvoiceId: invoiceId,
                      })
                    }
                  >
                    <Plus size={17} /> Record payment
                  </Button>
                ) : (
                  <>
                    <Button
                      onClick={() =>
                        select(
                          "RecordPayment",
                          "Record customer receipt",
                          undefined,
                          false,
                          undefined,
                          "Sales",
                        )
                      }
                    >
                      <Plus size={17} /> Customer receipt
                    </Button>
                    <Button
                      variant="outline"
                      onClick={() =>
                        select(
                          "RecordPayment",
                          "Record supplier payment",
                          undefined,
                          false,
                          undefined,
                          "Purchase",
                        )
                      }
                    >
                      <Plus size={17} /> Supplier payment
                    </Button>
                  </>
                ))}
            </>
          }
        />
      )}
      {!activeId && module.path === "/vouchers" && (
        <div className="tabs">
          {["journal", "payment", "receipt", "contra", "approvals"]
            .filter((tab) => tab !== "approvals" || hasPermission(user, "Vouchers.Approve"))
            .map((tab) => (
              <Link key={tab} href={"/vouchers/" + tab}>
                {label(tab[0].toUpperCase() + tab.slice(1))}
              </Link>
            ))}
        </div>
      )}
      {!activeId && module.path.startsWith("/invoices") && (
        <div className="tabs">
          <Link href="/invoices/sales">Sales</Link>
          <Link href="/invoices/purchases">Purchases</Link>
          <Link href="/invoices/outstanding">Outstanding</Link>
        </div>
      )}
      {activeId ? (
        <section className="panel">
          {detail.isPending ? (
            <Skeleton />
          ) : detail.error ? (
            <ErrorState
              error={detail.error}
              action={
                <Button variant="outline" onClick={() => detail.refetch()}>
                  <RefreshCw size={15} /> Reload
                </Button>
              }
            />
          ) : (
            <>
              <div className="record-actions">
                {flow(module, detailRow, user.UserId)
                  .filter(([, op]) => allowed(op))
                  .map(([title, op, confirm]) => (
                    <Button
                      key={op}
                      variant={op.includes("Reverse") ? "danger" : "outline"}
                      onClick={() =>
                        select(
                          op,
                          title,
                          detailRow,
                          confirm,
                          op === "RecordPayment" ? { InvoiceId: detailRow.Id } : undefined,
                        )
                      }
                    >
                      {title}
                    </Button>
                  ))}
                {module.path === "/accounts" && hasPermission(user, "Ledger.Read") && (
                  <Button asChild variant="outline">
                    <Link href={"/ledger/" + activeId}>Account ledger</Link>
                  </Button>
                )}
                {module.path.startsWith("/invoices") && hasPermission(user, "Payments.Read") && (
                  <Button asChild variant="outline">
                    <Link href={"/payments/by-invoice/" + activeId}>Invoice payments</Link>
                  </Button>
                )}
                {hasPermission(user, "Vouchers.Read") &&
                  [
                    detailRow.LinkedVoucherId,
                    detailRow.VoucherId,
                    detailRow.ReversalOfVoucherId,
                    detailRow.ReversalVoucherId,
                  ]
                    .filter(Boolean)
                    .map((v) => (
                      <Button asChild variant="outline" key={String(v)}>
                        <Link href={"/vouchers/" + String(v)}>
                          <ArrowUpRight size={14} /> Related voucher
                        </Link>
                      </Button>
                    ))}
                {detailRow.InvoiceId && hasPermission(user, "Invoices.Read") ? (
                  <Button asChild variant="outline">
                    <Link href={"/invoices/" + detailRow.InvoiceId}>Related invoice</Link>
                  </Button>
                ) : null}
              </div>
              <dl className="detail-grid">
                {amountFields(detailRow).map((field) => (
                  <div key={field}>
                    <dt>{label(field)}</dt>
                    <dd>
                      <Value
                        field={field}
                        value={detailRow[field]}
                        currency={String(detailRow.CurrencyCode ?? "PKR")}
                      />
                    </dd>
                  </div>
                ))}
              </dl>
              {Array.isArray(detailRow.Roles) && (
                <div className="detail-block">
                  <h3>Roles</h3>
                  <p>{detailRow.Roles.join(", ")}</p>
                  <h3>Permissions</h3>
                  <p>{Array.isArray(detailRow.Permissions) && detailRow.Permissions.join(", ")}</p>
                </div>
              )}
              {Array.isArray(detailRow.Entries) && (
                <div className="detail-block">
                  <h3>Voucher entries</h3>
                  <DataTable
                    rows={rowsOf(detailRow.Entries)}
                    fields={[
                      "AccountId",
                      "Description",
                      "DebitAmount",
                      "CreditAmount",
                      "ReferenceNumber",
                    ]}
                  />
                </div>
              )}
              {Array.isArray(detailRow.Items) && (
                <div className="detail-block">
                  <h3>Invoice items</h3>
                  <DataTable
                    rows={rowsOf(detailRow.Items)}
                    fields={[
                      "ItemCode",
                      "Description",
                      "Quantity",
                      "UnitPrice",
                      "DiscountAmount",
                      "TaxRate",
                      "TaxAmount",
                      "LineTotal",
                    ]}
                  />
                </div>
              )}
              {["CreatedAt", "ApprovedAt", "PostedAt", "ReversedOn"].some(
                (field) => detailRow[field],
              ) && (
                <div className="detail-block timeline">
                  <h3>Activity</h3>
                  {["CreatedAt", "ApprovedAt", "PostedAt", "ReversedOn"]
                    .filter((field) => detailRow[field])
                    .map((field) => (
                      <p key={field}>
                        {label(field)} <Value field={field} value={detailRow[field]} />
                      </p>
                    ))}
                </div>
              )}
            </>
          )}
        </section>
      ) : (
        <section className="panel">
          {!tree && module.filters && (
            <Filters
              operation={listOp}
              names={module.filters.filter(
                (n) => !Object.hasOwn(module.fixed ?? {}, n) && !(invoiceId && n === "InvoiceId"),
              )}
              values={filters}
              onChange={(name, value) => {
                setFilters((current) => ({ ...current, [name]: value }));
                setPage(1);
              }}
              kind={String(module.fixed?.InvoiceType ?? "")}
            />
          )}
          {list.isPending ? (
            <Skeleton />
          ) : list.error ? (
            <>
              {list.error instanceof ApiError &&
              list.error.status === 404 &&
              module.path === "/settings/accounting" ? (
                <Empty>Accounting settings are unavailable. Use Create to initialize them.</Empty>
              ) : (
                <ErrorState error={list.error} />
              )}
            </>
          ) : tree ? (
            <Tree rows={items} parent={null} visited={[]} />
          ) : (
            <DataTable
              rows={items}
              fields={module.columns}
              keyField={module.key}
              link={module.detail ? (row) => detailPath(module, row) : undefined}
              action={
                !module.detail && Boolean(allowed(module.update) || allowed(module.remove))
                  ? (row) => (
                      <div className="record-actions">
                        {allowed(module.update) && (
                          <Button
                            variant="outline"
                            onClick={() => select(module.update!, "Edit settings", row)}
                          >
                            Edit
                          </Button>
                        )}
                        {allowed(module.remove) && (
                          <Button
                            variant="danger"
                            onClick={() => select(module.remove!, "Delete settings", row, true)}
                          >
                            Delete
                          </Button>
                        )}
                      </div>
                    )
                  : undefined
              }
            />
          )}
          {paged && !tree && (
            <Pagination
              page={page}
              size={pageSize}
              total={Number(result.TotalCount ?? 0)}
              change={setPage}
            />
          )}
          {tree && Number(result.TotalCount ?? 0) > 200 && (
            <p className="notice">
              The account tree displays the first 200 accounts. Use the paginated list for the complete
              chart.
            </p>
          )}
        </section>
      )}
      {dialog && (
        <Dialog
          title={dialog.title}
          open
          change={(open) => {
            if (!open && !command.isPending) setDialog(null);
          }}
        >
          {dialog.confirm ? (
            <div className="editor">
              <p>Confirm {dialog.title.toLowerCase()}.</p>
              {command.error && <ErrorState error={command.error} />}
              <div className="form-actions">
                <Button variant="outline" onClick={() => setDialog(null)} disabled={command.isPending}>
                  Cancel
                </Button>
                <Button
                  variant={
                    dialog.op.includes("Delete") || dialog.op === "RemoveUser" ? "danger" : "default"
                  }
                  disabled={command.isPending}
                  onClick={() =>
                    void onSubmit(
                      dialog.op,
                      initialize(
                        operations[dialog.op].input,
                        dialog.row,
                        dialog.defaults,
                        dialog.requestKey,
                      ),
                    ).catch(() => undefined)
                  }
                >
                  Confirm
                </Button>
              </div>
            </div>
          ) : (
            <ContractForm
              operation={dialog.op}
              initial={initialize(
                operations[dialog.op].input,
                dialog.row,
                dialog.defaults,
                dialog.requestKey,
              )}
              options={{
                exclude: activeId,
                kind: dialog.kind,
                readOnly: dialog.row
                  ? ["InvoiceType", "VoucherType", "MappingType"]
                  : Object.keys(module.formDefaults ?? {}),
              }}
              submit={(data) => onSubmit(dialog.op, data)}
              button={dialog.title === "Create" ? "Save" : dialog.title}
              note={
                operations[dialog.op].input.includes("Reversal")
                  ? "Choose the accounting date for this operation."
                  : undefined
              }
            />
          )}
        </Dialog>
      )}
    </section>
  );
}
