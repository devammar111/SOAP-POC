"use client";
import { useState } from "react";
import { Controller, FormProvider, useForm, useFormContext, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import type { ZodType } from "zod";
import { Plus, Trash2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ErrorState } from "@/components/shared/states";
import { enums, roles, shapes, operations, type Field } from "@/lib/soap/registry";
import type { Operation } from "@/lib/soap/generated/contracts";
import { schemaFor } from "@/lib/validation/contracts";
import { useAccounting } from "@/providers/accounting";
import { label, money, today } from "@/lib/utils";
import { invoiceTotals, remaining, voucherTotals, positive } from "@/features/records/math";
import { ApiError } from "@/lib/soap/errors";
import type { Row } from "@/components/tables/data-table";
import { Picker, pickerNames } from "./picker";

type Options = { exclude?: string; kind?: string; readOnly?: string[] };
const typeOf = (field: Field) => field.cs.replace(/[?\[\]]/g, "");
export function initialize(shapeName: string, source?: Row, defaults?: Row, requestKey?: string): Row {
  return Object.fromEntries(
    shapes[shapeName].fields.map((field) => {
      const name = field.name,
        value = source?.[name];
      if (defaults && Object.hasOwn(defaults, name)) return [name, defaults[name]];
      if (name === "Version") return [name, source?.ConcurrencyVersion ?? ""];
      if (name === "IdempotencyKey") return [name, requestKey ?? ""];
      if (name === "PartyId" && source) return [name, source.CustomerId ?? source.SupplierId ?? ""];
      if (name === "Id" && source?.UserId) return [name, source.UserId];
      if (name === "Roles") return [name, value ?? []];
      if (shapes[field.type]) {
        const entry = shapes[field.type].fields[0];
        if (entry?.many) {
          return [
            name,
            Array.isArray(value)
              ? value.map((item) => initialize(entry.type, item))
              : Array.from({ length: name === "Entries" ? 2 : 1 }, () => initialize(entry.type)),
          ];
        }
        return [name, initialize(field.type, source, defaults, requestKey)];
      }
      if (value !== undefined) return [name, value];
      if (field.cs.endsWith("?")) return [name, null];
      if (field.type === "boolean") return [name, ["IsActive", "IsPostingAccount"].includes(name)];
      if (field.type === "decimal") return [name, name === "Quantity" ? "1" : "0"];
      if (field.type === "int") return [name, name === "Page" ? 1 : name === "PageSize" ? 20 : 0];
      if (typeOf(field) === "DateOnly") return [name, today()];
      return [
        name,
        name === "CurrencyCode" || name === "BaseCurrency" ? "PKR" : (enums[typeOf(field)]?.[0] ?? ""),
      ];
    }),
  );
}

function ControlField({
  descriptor: field,
  path,
  options,
}: {
  descriptor: Field;
  path: string;
  options: Options;
}) {
  const { control } = useFormContext<Row>();
  const kinds = useWatch({ control, name: ["InvoiceType", "Invoice.InvoiceType"] });
  const nested = shapes[field.type];
  if (["IdempotencyKey", "Version", "Id", "UserId"].includes(field.name)) return null;
  if (nested && field.name !== "Roles")
    return nested.fields[0]?.many ? (
      <ArrayField path={path} type={nested.fields[0].type} options={options} />
    ) : (
      <Fields shape={field.type} prefix={path} options={options} />
    );
  const readOnly = options.readOnly?.includes(field.name),
    choices = enums[typeOf(field)];
  return (
    <Controller
      name={path}
      control={control}
      render={({ field: binding, fieldState }) => {
        const value = String(binding.value ?? ""),
          set = binding.onChange,
          name = pickerNames[field.name] ?? label(field.name);
        return (
          <div className="control">
            <label htmlFor={path}>{name}</label>
            {pickerNames[field.name] ? (
              <Picker
                field={field}
                id={value}
                change={set}
                exclude={options.exclude}
                kind={String(kinds[0] ?? kinds[1] ?? options.kind ?? "")}
              />
            ) : field.name === "Roles" ? (
              <div className="role-grid">
                {roles.map((role) => (
                  <label key={role}>
                    <input
                      type="checkbox"
                      checked={Array.isArray(binding.value) && binding.value.includes(role)}
                      onChange={(e) =>
                        set(
                          e.target.checked
                            ? [...(Array.isArray(binding.value) ? binding.value : []), role]
                            : (Array.isArray(binding.value) ? binding.value : []).filter(
                                (r) => r !== role,
                              ),
                        )
                      }
                    />
                    {role}
                  </label>
                ))}
              </div>
            ) : choices ? (
              <select
                id={path}
                value={value}
                disabled={readOnly}
                onChange={(e) => set(e.target.value || (field.cs.endsWith("?") ? null : ""))}
              >
                {field.cs.endsWith("?") && <option value="">Any</option>}
                {choices.map((item) => (
                  <option key={item} value={item}>
                    {label(item)}
                  </option>
                ))}
              </select>
            ) : field.type === "boolean" ? (
              <select
                id={path}
                value={value}
                onChange={(e) => set(e.target.value === "" ? null : e.target.value === "true")}
              >
                {field.cs.endsWith("?") && <option value="">Any</option>}
                <option value="true">{field.name === "IsClosed" ? "Closed" : "Yes"}</option>
                <option value="false">{field.name === "IsClosed" ? "Open" : "No"}</option>
              </select>
            ) : (
              <input
                id={path}
                value={value}
                readOnly={readOnly || ["CurrencyCode", "BaseCurrency"].includes(field.name)}
                type={
                  typeOf(field) === "DateOnly"
                    ? "date"
                    : /password/i.test(field.name)
                      ? "password"
                      : field.type === "int"
                        ? "number"
                        : field.name === "Email"
                          ? "email"
                          : "text"
                }
                inputMode={field.type === "decimal" ? "decimal" : undefined}
                autoComplete={
                  field.name === "CurrentPassword"
                    ? "current-password"
                    : /password/i.test(field.name)
                      ? "new-password"
                      : undefined
                }
                onChange={(e) =>
                  set(
                    field.type === "int"
                      ? Number(e.target.value)
                      : e.target.value || (field.cs.endsWith("?") ? null : ""),
                  )
                }
              />
            )}
            {fieldState.error && <small role="alert">{fieldState.error.message}</small>}
          </div>
        );
      }}
    />
  );
}
function Fields({ shape, prefix, options }: { shape: string; prefix?: string; options: Options }) {
  return (
    <div className="form-grid">
      {shapes[shape].fields.map((field) => (
        <ControlField
          key={field.name}
          descriptor={field}
          path={prefix ? prefix + "." + field.name : field.name}
          options={options}
        />
      ))}
    </div>
  );
}
function ArrayField({ path, type, options }: { path: string; type: string; options: Options }) {
  const { control, setValue } = useFormContext<Row>(),
    value = useWatch({ control, name: path }),
    rows = Array.isArray(value) ? value : [];
  return (
    <section className="line-editor">
      <div className="section-heading">
        <h3>{label(path.split(".").at(-1)!)}</h3>
        <Button
          type="button"
          variant="outline"
          onClick={() => setValue(path, [...rows, initialize(type)])}
        >
          <Plus size={16} /> Add line
        </Button>
      </div>
      {rows.map((_, i) => (
        <div className="line-row" key={i}>
          <Fields shape={type} prefix={path + "." + i} options={options} />
          <button
            className="icon-button"
            type="button"
            aria-label={"Remove line " + (i + 1)}
            onClick={() =>
              setValue(
                path,
                rows.filter((_, index) => index !== i),
              )
            }
          >
            <Trash2 size={17} />
          </button>
        </div>
      ))}
    </section>
  );
}

export function ContractForm({
  operation,
  initial,
  submit,
  options = {},
  button = "Save",
  note,
}: {
  operation: Operation;
  initial: Row;
  submit: (data: Row) => Promise<unknown>;
  options?: Options;
  button?: string;
  note?: string;
}) {
  const input = operations[operation].input;
  const form = useForm<Row>({
    defaultValues: initial,
    resolver: zodResolver(schemaFor(input) as ZodType<Row, Row>),
  });
  const [error, setError] = useState<unknown>();
  const values = useWatch({ control: form.control });
  const invoice = useAccounting(
    "GetInvoiceById",
    { Id: values.InvoiceId },
    operation === "RecordPayment" && Boolean(values.InvoiceId),
  ).data;
  const document = (values.Voucher ?? values.Invoice ?? values) as Row;
  const voucher = Array.isArray(document.Entries) ? voucherTotals(document.Entries) : null;
  const totals = Array.isArray(document.Items) ? invoiceTotals(document.Items) : null;
  return (
    <FormProvider {...form}>
      <form
        className="editor"
        onSubmit={form.handleSubmit(async (data) => {
          setError(undefined);
          try {
            if (voucher && !voucher.balanced)
              throw new ApiError(422, {
                code: "UNBALANCED_VOUCHER",
                message: "Enter at least two valid lines and balance debits against credits.",
              });
            if (totals && (totals.invalid || !totals.total.gt(0)))
              throw new ApiError(422, {
                code: "VALIDATION_ERROR",
                message: "Check item quantities, discounts and tax rates.",
              });
            if (
              operation === "RecordPayment" &&
              (!invoice ||
                !positive(data.Amount) ||
                remaining(invoice.OutstandingAmount, data.Amount).isNegative())
            )
              throw new ApiError(422, {
                code: "PAYMENT_EXCEEDS_OUTSTANDING_AMOUNT",
                message: "Enter a positive amount up to the selected invoice's outstanding balance.",
              });
            if (
              data.IsClosed === true &&
              operation === "UpdateAccountingPeriod" &&
              !window.confirm("Close this period? Posting in the period will be blocked.")
            )
              return;
            if (
              operation === "RecordPayment" &&
              !window.confirm("Record this payment and post its voucher?")
            )
              return;
            await submit(data);
          } catch (error) {
            setError(error);
          }
        })}
      >
        {note && <p className="notice">{note}</p>}
        <Fields shape={input} options={options} />
        {voucher && (
          <div className="preview-totals">
            <span>
              Debit <strong>{money(voucher.debit)}</strong>
            </span>
            <span>
              Credit <strong>{money(voucher.credit)}</strong>
            </span>
            <span>
              Difference <strong>{money(voucher.difference)}</strong>
            </span>
            <span className={voucher.balanced ? "status paid" : "status pendingapproval"}>
              {voucher.balanced ? "Balanced" : "Unbalanced"}
            </span>
          </div>
        )}
        {totals && (
          <div className="preview-totals">
            <span>
              Subtotal <strong>{money(totals.gross)}</strong>
            </span>
            <span>
              Discount <strong>{money(totals.discount)}</strong>
            </span>
            <span>
              Tax <strong>{money(totals.tax)}</strong>
            </span>
            <span>
              Estimated total <strong>{money(totals.total)}</strong>
            </span>
          </div>
        )}
        {invoice && (
          <div className="preview-totals">
            <span>
              Invoice total <strong>{money(invoice.TotalAmount)}</strong>
            </span>
            <span>
              Paid <strong>{money(invoice.PaidAmount)}</strong>
            </span>
            <span>
              Outstanding <strong>{money(invoice.OutstandingAmount)}</strong>
            </span>
            <span>
              Remaining <strong>{money(remaining(invoice.OutstandingAmount, values.Amount))}</strong>
            </span>
          </div>
        )}
        {Object.keys(form.formState.errors).length > 0 && (
          <p role="alert" className="form-error">
            Check the marked fields before submitting.
          </p>
        )}
        {Boolean(error) && <ErrorState error={error} />}
        <div className="form-actions">
          <Button type="submit" disabled={form.formState.isSubmitting}>
            {form.formState.isSubmitting ? "Submitting…" : button}
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
