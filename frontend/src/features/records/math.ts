import Decimal from "decimal.js";
import type { Row } from "@/components/tables/data-table";
const Precise = Decimal.clone({ precision: 48, rounding: Decimal.ROUND_HALF_UP });
const decimal = (value: unknown) => {
  try {
    return new Precise(String(value ?? "0"));
  } catch {
    return new Precise(0);
  }
};
export function voucherTotals(lines: Row[]) {
  let debit = decimal(0),
    credit = decimal(0),
    invalid = false;
  for (const row of lines) {
    const d = decimal(row.DebitAmount),
      c = decimal(row.CreditAmount);
    invalid ||= d.isNegative() || c.isNegative() || d.gt(0) === c.gt(0);
    debit = debit.plus(d);
    credit = credit.plus(c);
  }
  return {
    debit,
    credit,
    difference: debit.minus(credit),
    balanced: lines.length >= 2 && !invalid && debit.gt(0) && debit.eq(credit),
  };
}
export function invoiceTotals(lines: Row[]) {
  let gross = decimal(0),
    discount = decimal(0),
    tax = decimal(0),
    invalid = false;
  for (const row of lines) {
    const quantity = decimal(row.Quantity),
      d = decimal(row.DiscountAmount),
      rate = decimal(row.TaxRate);
    const subtotal = quantity.times(decimal(row.UnitPrice)).toDecimalPlaces(4);
    invalid ||= quantity.lte(0) || d.gt(subtotal) || rate.gt(100);
    gross = gross.plus(subtotal);
    discount = discount.plus(d);
    tax = tax.plus(subtotal.minus(d).times(rate).div(100).toDecimalPlaces(4));
  }
  return { gross, discount, tax, total: gross.minus(discount).plus(tax), invalid };
}
export const remaining = (outstanding: string, amount: unknown) =>
  decimal(outstanding).minus(decimal(amount));
export const positive = (amount: unknown) => decimal(amount).gt(0);
