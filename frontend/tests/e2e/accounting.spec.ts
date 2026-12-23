import { expect, test, type APIRequestContext } from "@playwright/test";
import type { Operation, Operations } from "../../src/lib/soap/generated/contracts";
const base = process.env.E2E_BASE_URL ?? "http://localhost:3100";
const demo = "11111111-1111-4111-8111-111111111111";
const password = process.env.E2E_PASSWORD;
const date = new Date().toISOString().slice(0, 10);
const headers = { Origin: base, "x-accounting-request": "1" };
const key = () => crypto.randomUUID();
interface Session {
  csrf: string;
  user: { Username: string; OrganizationId: string };
}
async function signIn(
  api: APIRequestContext,
  username: string,
  organizationId = demo,
): Promise<Session> {
  const response = await api.post("/api/auth/login", {
    headers,
    data: { UsernameOrEmail: username, Password: password, OrganizationId: organizationId },
  });
  expect(response.status()).toBe(200);
  const body = await response.json();
  expect(body).not.toHaveProperty("AccessToken");
  expect(body).not.toHaveProperty("RefreshToken");
  return body;
}
async function call<O extends Operation>(
  api: APIRequestContext,
  session: Session,
  op: O,
  input: unknown,
): Promise<Operations[O]["output"]> {
  const reply = await api.post("/api/accounting/" + op, {
    headers: { ...headers, "x-csrf-token": session.csrf },
    data: input,
  });
  expect(reply.status(), op + " " + (reply.ok() ? "" : await reply.text())).toBe(200);
  return reply.json();
}
type AccountKind = "Asset" | "Revenue" | "Equity";
function account(code: string, name: string, type: AccountKind) {
  return {
    AccountCode: code,
    AccountName: name,
    AccountType: type,
    ParentAccountId: null,
    Description: null,
    IsPostingAccount: true,
    IsActive: true,
  };
}
test.beforeEach(() => {
  if (!password) throw Error("Set E2E_PASSWORD for the isolated test Compose project.");
});

test("browser login, protected navigation, viewer permissions and logout", async ({ page, context }) => {
  await page.goto("/accounts");
  await expect(page).toHaveURL(/login/);
  await page.getByLabel("Username or email").fill("viewer");
  await page.getByLabel("Organization ID").fill(demo);
  await page.getByLabel("Password", { exact: true }).fill("invalid-password");
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page.getByRole("alert").filter({ hasText: /Invalid/ })).toBeVisible();
  await page.getByLabel("Password", { exact: true }).fill(password!);
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page.getByRole("heading", { name: "Financial dashboard" })).toBeVisible();
  await page.goto("/settings");
  const palette = () =>
    page.locator("body").evaluate((body) =>
      [body, body.querySelector(".sidebar")!, body.querySelector(".topbar")!].map(
        (element) => getComputedStyle(element).backgroundColor,
      ),
    );
  await expect(page.getByRole("radio", { name: "Green" })).toBeChecked();
  const green = await palette();
  await page.getByRole("radio", { name: "Purple" }).check();
  await expect
    .poll(async () => (await palette()).every((color, index) => color !== green[index]))
    .toBe(true);
  const purple = await palette();
  await page.reload();
  await expect(page.getByRole("radio", { name: "Purple" })).toBeChecked();
  await expect.poll(palette).toEqual(purple);
  const links = page.getByRole("navigation");
  await links.getByRole("link", { name: "Chart of accounts" }).click();
  await expect.poll(palette).toEqual(purple);
  await expect(page.getByRole("link", { name: "1010", exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: "Create", exact: true })).toHaveCount(0);
  const stored = await context.cookies();
  expect(stored.find((cookie) => cookie.name === "accounting_session")?.httpOnly).toBe(true);
  const browserStorage = await page.evaluate(() => [
    document.cookie,
    ...Object.keys(localStorage),
    ...Object.keys(sessionStorage),
  ]);
  expect(browserStorage.join(" ")).not.toMatch(/access.?token|refresh.?token|accounting_session/i);
  const rejected = await page.request.post("/api/accounting/GetAccounts", {
    data: { Page: 1, PageSize: 10, Descending: false },
  });
  expect(rejected.status()).toBe(403);
  await page.getByLabel("Account menu").click();
  await page.getByRole("button", { name: "Sign out" }).click();
  await expect(page).toHaveURL(/login/);
  expect((await page.request.get("/api/auth/session")).status()).toBe(401);
});

test("isolated organization issues PKR 50,000 sales invoice and posts PKR 20,000 partial receipt", async ({ page }) => {
  const request = page.request;
  let session = await signIn(request, "superadmin");
  const original = await call(request, session, "GetAccounts", {
    Page: 1,
    PageSize: 1,
    Descending: false,
  });
  const org = await call(request, session, "CreateOrganization", {
    Name: "Finance acceptance " + key(),
  });
  session = await signIn(request, "superadmin", org.Id);
  const suffix = key().slice(0, 8);
  for (const [name, role] of [
    ["maker", "Accountant"],
    ["checker", "FinanceManager"],
    ["reader", "Viewer"],
  ]) {
    const username = name + "-" + suffix;
    await call(request, session, "CreateUser", {
      Username: username,
      Email: username + "@example.test",
      Password: password,
      Roles: [role],
    });
  }
  const receivable = await call(
    request,
    session,
    "CreateAccount",
    account("1100", "Accounts receivable", "Asset"),
  );
  const cash = await call(request, session, "CreateAccount", account("1010", "Cash", "Asset"));
  const revenue = await call(
    request,
    session,
    "CreateAccount",
    account("4100", "Sales revenue", "Revenue"),
  );
  const equity = await call(request, session, "CreateAccount", account("3100", "Capital", "Equity"));
  const transient = await call(
    request,
    session,
    "CreateAccount",
    account("9999", "Disposable account", "Asset"),
  );
  await call(request, session, "UpdateAccount", {
    Id: transient.Id,
    Account: account("9999", "Updated account", "Asset"),
  });
  await call(request, session, "DeleteAccount", { Id: transient.Id });
  await call(request, session, "CreateAccountMapping", {
    MappingType: "Receivables",
    AccountId: receivable.Id,
  });
  await call(request, session, "CreateAccountMapping", { MappingType: "Cash", AccountId: cash.Id });
  await call(request, session, "CreateAccountingPeriod", {
    Name: "Acceptance",
    StartDate: date.slice(0, 4) + "-01-01",
    EndDate: date.slice(0, 4) + "-12-31",
    IsClosed: false,
  });
  const customer = await call(request, session, "CreateCustomer", {
    Code: "TEST",
    Name: "Acceptance customer",
    Email: null,
  });
  session = await signIn(request, "maker-" + suffix, org.Id);
  const invoice = await call(request, session, "CreateInvoice", {
    InvoiceType: "Sales",
    PartyId: customer.Id,
    InvoiceDate: date,
    DueDate: date,
    CurrencyCode: "PKR",
    ReferenceNumber: null,
    Notes: null,
    Items: [
      {
        ItemCode: "SERVICE",
        Description: "Acceptance service",
        Quantity: "1",
        UnitPrice: "50000",
        DiscountAmount: "0",
        TaxRate: "0",
        AccountId: revenue.Id,
      },
    ],
  });
  expect(invoice.Status).toBe("Draft");
  const voucher = await call(request, session, "CreateVoucher", {
    VoucherType: "Journal",
    VoucherDate: date,
    CurrencyCode: "PKR",
    ReferenceNumber: null,
    Description: "Capital test",
    Entries: [
      { AccountId: cash.Id, DebitAmount: "100", CreditAmount: "0" },
      { AccountId: equity.Id, DebitAmount: "0", CreditAmount: "100" },
    ],
  });
  const submitted = await call(request, session, "SubmitVoucherForApproval", {
    Id: voucher.Id,
    Version: voucher.ConcurrencyVersion,
  });
  session = await signIn(request, "checker-" + suffix, org.Id);
  const journal = await call(request, session, "ApproveVoucher", {
    Id: voucher.Id,
    Version: submitted.ConcurrencyVersion,
  });
  const posted = await call(request, session, "PostVoucher", {
    Id: voucher.Id,
    Version: journal.ConcurrencyVersion,
    IdempotencyKey: key(),
  });
  expect(posted.Status).toBe("Posted");
  await call(request, session, "ReverseVoucher", {
    Id: voucher.Id,
    Version: posted.ConcurrencyVersion,
    IdempotencyKey: key(),
    Date: date,
  });
  const approved = await call(request, session, "ApproveInvoice", {
    Id: invoice.Id,
    Version: invoice.ConcurrencyVersion,
  });
  const issued = await call(request, session, "IssueInvoice", {
    Id: invoice.Id,
    Version: approved.ConcurrencyVersion,
    IdempotencyKey: key(),
  });
  expect(issued.Status).toBe("Issued");
  const sale = await call(request, session, "GetVoucherById", { Id: issued.LinkedVoucherId });
  expect(Number(sale.Entries.find((line) => line.AccountId === receivable.Id)?.DebitAmount)).toBe(50000);
  expect(Number(sale.Entries.find((line) => line.AccountId === revenue.Id)?.CreditAmount)).toBe(50000);
  session = await signIn(request, "maker-" + suffix, org.Id);
  const data = {
    InvoiceId: invoice.Id,
    PaymentDate: date,
    Amount: "20000",
    PaymentMethod: "Cash",
    ReferenceNumber: "Acceptance-" + suffix,
    BankOrCashAccountId: cash.Id,
    IdempotencyKey: key(),
  };
  const payment = await call(request, session, "RecordPayment", data);
  const replay = await call(request, session, "RecordPayment", data);
  expect(replay.Id).toBe(payment.Id);
  const updated = await call(request, session, "GetInvoiceById", { Id: invoice.Id });
  expect(Number(updated.OutstandingAmount)).toBe(30000);
  const receipt = await call(request, session, "GetVoucherById", { Id: payment.VoucherId });
  expect(Number(receipt.Entries.find((line) => line.AccountId === cash.Id)?.DebitAmount)).toBe(20000);
  expect(Number(receipt.Entries.find((line) => line.AccountId === receivable.Id)?.CreditAmount)).toBe(
    20000,
  );
  const ledger = await call(request, session, "GetLedgerByAccount", {
    AccountId: receivable.Id,
    From: date,
    To: date,
    Page: 1,
    PageSize: 20,
  });
  expect(ledger.Items.some((line) => line.VoucherId === payment.VoucherId)).toBe(true);
  const trial = await call(request, session, "GetTrialBalance", { From: date, To: date });
  expect(trial.TotalDebit).toBe(trial.TotalCredit);
  const income = await call(request, session, "GetProfitAndLoss", { From: date, To: date });
  expect(Number(income.Revenue)).toBe(50000);
  const excessive = await request.post("/api/accounting/RecordPayment", {
    headers: { ...headers, "x-csrf-token": session.csrf },
    data: { ...data, Amount: "30001", ReferenceNumber: "Excess-" + suffix, IdempotencyKey: key() },
  });
  expect(excessive.status()).toBe(422);
  const final = await call(request, session, "RecordPayment", {
    ...data,
    Amount: "30000",
    ReferenceNumber: "Final-" + suffix,
    IdempotencyKey: key(),
  });
  expect((await call(request, session, "GetInvoiceById", { Id: invoice.Id })).Status).toBe("Paid");
  session = await signIn(request, "checker-" + suffix, org.Id);
  await call(request, session, "ReversePayment", { Id: final.Id, Date: date, IdempotencyKey: key() });
  expect(
    Number((await call(request, session, "GetInvoiceById", { Id: invoice.Id })).OutstandingAmount),
  ).toBe(30000);
  session = await signIn(request, "reader-" + suffix, org.Id);
  expect((await call(request, session, "GetInvoiceById", { Id: invoice.Id })).Status).toBe(
    "PartiallyPaid",
  );
  const denied = await request.post("/api/accounting/RecordPayment", {
    headers: { ...headers, "x-csrf-token": session.csrf },
    data,
  });
  expect(denied.status()).toBe(403);
  const otherTenant = await request.post("/api/accounting/GetAccountById", {
    headers: { ...headers, "x-csrf-token": session.csrf },
    data: { Id: original.Items[0].Id },
  });
  expect(otherTenant.status()).toBe(404);
  await page.goto("/reports/trial-balance");
  await expect(page.getByRole("heading", { name: "Trial balance" })).toBeVisible();
  await expect(page.getByText("Balanced", { exact: true })).toBeVisible();
  await page.goto("/reports/profit-and-loss");
  await expect(page.getByRole("heading", { name: "Profit and loss" })).toBeVisible();
  await expect(page.locator(".metric").filter({ hasText: /^Revenue/ })).toContainText("50,000.00");
});

test("concurrent requests share one refresh and an invalid cookie expires the session", async ({
  request,
  browser,
}) => {
  const session = await signIn(request, "viewer");
  await new Promise((resolve) => setTimeout(resolve, 44000));
  const replies = await Promise.all(Array.from({ length: 6 }, () => request.get("/api/auth/session")));
  for (const reply of replies) {
    expect(reply.status()).toBe(200);
    const contents = await reply.json();
    expect(contents.csrf).toBe(session.csrf);
    expect(contents.user.Username).toBe("viewer");
    expect(contents).not.toHaveProperty("AccessToken");
  }
  const invalid = await browser.newContext({ baseURL: base });
  try {
    await invalid.addCookies([
      { name: "accounting_session", value: "a".repeat(64), url: base, httpOnly: true },
    ]);
    expect((await invalid.request.get("/api/auth/session")).status()).toBe(401);
    const tab = await invalid.newPage();
    await tab.goto("/dashboard");
    await expect(tab).toHaveURL(/login/);
  } finally {
    await invalid.close();
  }
});
