import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { envelope, readReply, xmlTree } from "@/lib/soap/xml";
import operations from "@/lib/soap/generated/definitions.json";
import { schemaFor } from "@/lib/validation/contracts";
const sample = (path: string) =>
  readFileSync(new URL("../../../docs/SoapRequests/" + path, import.meta.url), "utf8");
describe("captured SOAP contracts", () => {
  it("escapes XML values and uses the actual SOAPAction and element order", () => {
    const xml = envelope(
      "Login",
      {
        UsernameOrEmail: "a<&",
        Password: "x<&",
        OrganizationId: "11111111-1111-4111-8111-111111111111",
      },
      new URL("http://localhost:8080"),
      false,
      "id",
    );
    expect(xml).toContain("a&lt;&amp;");
    expect(xml.indexOf("UsernameOrEmail")).toBeLessThan(xml.indexOf("Password"));
    expect(operations.Login.action).toBe("urn:accounting:auth:v1/Login");
    expect(operations.GetTrialBalance.alternate).toBe("/soap/v1/LedgerService12.svc");
  });
  it("preserves accounts, nulls and nested decimal data across namespace changes", () => {
    const result = readReply(
      "GetInvoiceById",
      sample("Invoice/GetInvoiceById.response.xml")
        .replaceAll("d:", "data:")
        .replace("xmlns:d=", "xmlns:data="),
      "test",
    );
    expect(result.Items.length).toBeGreaterThan(0);
    expect(typeof result.OutstandingAmount).toBe("string");
    expect(result.SupplierId).toBeNull();
    const accounts = readReply("GetAccounts", sample("Account/GetAccounts.response.xml"), "test");
    expect(typeof accounts.Items[0].AccountCode).toBe("string");
    expect(typeof accounts.TotalCount).toBe("number");
  });
  it("parses typed SOAP faults and rejects malformed XML and document types", () => {
    expect(() =>
      readReply("GetAccounts", sample("Faults/AnonymousAccountRead.response.xml"), "test"),
    ).toThrow("valid bearer token");
    expect(() => xmlTree("<broken>")).toThrow();
    expect(() => xmlTree("<!DOCTYPE value [<!ENTITY e 'expansion'>]><value>&e;</value>")).toThrow(
      "Disallowed",
    );
  });
  it("rejects unknown fields and validates monetary precision", () => {
    expect(
      schemaFor("EntryData").safeParse({
        AccountId: "11111111-1111-4111-8111-111111111111",
        DebitAmount: "0.00001",
        CreditAmount: "0",
      }).success,
    ).toBe(false);
    expect(schemaFor("EmptyInput").safeParse({ OrganizationId: "different-tenant" }).success).toBe(
      false,
    );
  });
});
