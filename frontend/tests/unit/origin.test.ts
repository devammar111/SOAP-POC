import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { verifyOrigin } from "@/lib/auth/http";

vi.mock("server-only", () => ({}));

function request(origin: string | null, marker = "1") {
  const headers = new Headers({ "x-accounting-request": marker });
  if (origin !== null) headers.set("origin", origin);
  return new Request("http://localhost:3000/api/auth/login", { method: "POST", headers });
}

describe("request origin verification", () => {
  beforeEach(() => {
    vi.stubEnv("APP_URL", "http://localhost:3000");
    vi.stubEnv("SESSION_SECRET", "a".repeat(64));
  });
  afterEach(() => vi.unstubAllEnvs());

  it.each(["http://localhost:3000", "http://127.0.0.1:3000", "http://[::1]:3000"])(
    "accepts %s on the configured development port",
    (origin) => expect(() => verifyOrigin(request(origin))).not.toThrow(),
  );

  it.each([
    null,
    "null",
    "http://127.0.0.1:4000",
    "https://127.0.0.1:3000",
    "http://example.test:3000",
    "http://localhost.example.test:3000",
  ])("rejects the untrusted origin %s", (origin) =>
    expect(() => verifyOrigin(request(origin))).toThrow("could not be verified"),
  );

  it("still requires the custom request header", () => {
    expect(() => verifyOrigin(request("http://127.0.0.1:3000", ""))).toThrow("could not be verified");
  });

  it("requires the one configured HTTPS origin", () => {
    vi.stubEnv("APP_URL", "https://accounting.example.test");
    expect(() => verifyOrigin(request("https://accounting.example.test"))).not.toThrow();
    expect(() => verifyOrigin(request("https://other.example.test"))).toThrow("could not be verified");
    expect(() => verifyOrigin(request("http://127.0.0.1:3000"))).toThrow("could not be verified");
  });
});
