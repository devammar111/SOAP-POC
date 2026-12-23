import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";
import Decimal from "decimal.js";
import { format, startOfYear } from "date-fns";
export const cn = (...args: ClassValue[]) => twMerge(clsx(args));
export const today = () => format(new Date(), "yyyy-MM-dd");
export const yearRange = () => ({ From: format(startOfYear(new Date()), "yyyy-MM-dd"), To: today() });
export function label(name: string) {
  return name.replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/([A-Z])([A-Z][a-z])/g, "$1 $2");
}
export function money(value: unknown, currency = "PKR") {
  if (value === null || value === undefined || value === "") return "—";
  const decimal = new Decimal(String(value));
  const [whole, fraction] = decimal.toFixed(Math.max(2, decimal.decimalPlaces())).split(".");
  const formatted = new Intl.NumberFormat("en-PK", { maximumFractionDigits: 0 }).format(BigInt(whole));
  return (
    currency + " " + (decimal.isNegative() && whole === "-0" ? "-" : "") + formatted + "." + fraction
  );
}
export function csvCell(value: unknown) {
  let text =
    value === null || value === undefined
      ? ""
      : typeof value === "object"
        ? JSON.stringify(value)
        : String(value);
  if (/^[\s\uFEFF]*[=+\-@]|^[\t\r\n]/.test(text) && !/^-[0-9]+(\.[0-9]+)?$/.test(text))
    text = "'" + text;
  return '"' + text.replaceAll('"', '""') + '"';
}
