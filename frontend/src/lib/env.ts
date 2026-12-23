import "server-only";
import { z } from "zod";
export const isLoopback = (url: URL) => ["localhost", "127.0.0.1", "[::1]"].includes(url.hostname);
const settings = z.object({
  SOAP_API_BASE_URL: z.url().default("http://localhost:8080"),
  APP_URL: z.url().default("http://localhost:3000"),
  SOAP_REQUEST_TIMEOUT_MS: z.coerce.number().int().min(1000).max(60000).default(15000),
  SESSION_SECRET: z.string().regex(/^[0-9a-f]{64}$/i),
  REDIS_URL: z.url().default("redis://127.0.0.1:6379"),
  SOAP_LEDGER_PROTOCOL: z.enum(["1.1", "1.2"]).default("1.1"),
  ALLOW_INSECURE_SOAP: z.enum(["true", "false"]).default("false"),
});
export function env() {
  const result = settings.safeParse(process.env);
  if (!result.success)
    throw Error("Invalid configuration: " + result.error.issues.map((x) => x.path.join(".")).join(", "));
  const e = result.data,
    app = new URL(e.APP_URL),
    soap = new URL(e.SOAP_API_BASE_URL);
  if (app.protocol !== "https:" && !isLoopback(app))
    throw Error("APP_URL requires HTTPS outside localhost.");
  if (
    soap.protocol !== "https:" &&
    !(soap.protocol === "http:" && (isLoopback(soap) || e.ALLOW_INSECURE_SOAP === "true"))
  )
    throw Error("SOAP requires HTTPS outside the trusted development network.");
  if (!["redis:", "rediss:"].includes(new URL(e.REDIS_URL).protocol))
    throw Error("Invalid Redis protocol.");
  return e;
}
