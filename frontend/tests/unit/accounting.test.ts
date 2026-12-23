import { describe, expect, it } from "vitest";
import { invoiceTotals, remaining, voucherTotals } from "@/features/records/math";
import { csvCell, money } from "@/lib/utils";
import { hasAllPermissions, hasPermission } from "@/lib/auth/permissions";
describe("accounting arithmetic", () => {
  it("balances exact decimal strings", () => {
    const rows = [
      { DebitAmount: "0.1", CreditAmount: "0" },
      { DebitAmount: "0.2", CreditAmount: "0" },
      { DebitAmount: "0", CreditAmount: "0.3" },
    ];
    expect(voucherTotals(rows).balanced).toBe(true);
    expect(voucherTotals([...rows, { DebitAmount: "1", CreditAmount: "1" }]).balanced).toBe(false);
    expect(voucherTotals(rows.slice(0, 2)).balanced).toBe(false);
  });
  it("computes invoice tax and payment balances without floating point", () => {
    const result = invoiceTotals([
      { Quantity: "3", UnitPrice: "12.5001", DiscountAmount: "0.0001", TaxRate: "18" },
    ]);
    expect(result.total.toFixed(4)).toBe("44.2502");
    expect(remaining("50000", "20000").toString()).toBe("30000");
    expect(remaining("100", "100.0001").isNegative()).toBe(true);
    expect(money("999999999999999.9999")).toContain("999,999,999,999,999.9999");
  });
  it("escapes spreadsheet formulas and preserves signed numbers", () => {
    expect(csvCell(" =HYPERLINK(1)")).toContain("' =");
    expect(csvCell("-100.0100")).toBe('"-100.0100"');
    expect(csvCell('Description with "quotes"')).toBe('"Description with ""quotes"""');
  });
  it("recognizes effective permissions", () => {
    const viewer = {
      UserId: "user",
      OrganizationId: "a",
      Username: "viewer",
      Roles: ["Viewer"],
      Permissions: ["Invoices.Read"],
    };
    expect(hasPermission(viewer, "Invoices.Read")).toBe(true);
    expect(hasAllPermissions(viewer, ["Invoices.Read", "Invoices.Issue"])).toBe(false);
  });
});
