import "server-only";
import { timingSafeEqual } from "node:crypto";
import { env, isLoopback } from "@/lib/env";
import { ApiError } from "@/lib/soap/errors";
function matchesOrigin(origin: string | null, configured: URL): boolean {
  if (origin === configured.origin) return true;
  if (!origin || configured.protocol !== "http:" || !isLoopback(configured)) return false;

  try {
    const local = new URL(origin);
    return (
      origin === local.origin &&
      local.protocol === configured.protocol &&
      local.port === configured.port &&
      isLoopback(local)
    );
  } catch {
    return false;
  }
}

export function verifyOrigin(request: Request) {
  const configured = new URL(env().APP_URL);
  if (
    !matchesOrigin(request.headers.get("origin"), configured) ||
    request.headers.get("x-accounting-request") !== "1"
  ) {
    throw new ApiError(403, {
      code: "CSRF_REJECTED",
      message: `The request could not be verified. Open ${configured.origin} and try again.`,
    });
  }
}
export function verifyCsrf(request: Request, expected: string) {
  const actual = request.headers.get("x-csrf-token") ?? "";
  const bytes = Buffer.from(actual),
    target = Buffer.from(expected);
  if (bytes.length !== target.length || !timingSafeEqual(bytes, target))
    throw new ApiError(403, { code: "CSRF_REJECTED", message: "Refresh the page and try again." });
}
export async function inputJson(request: Request): Promise<unknown> {
  const reader = request.body?.getReader();
  if (!reader || !request.headers.get("content-type")?.startsWith("application/json"))
    throw new ApiError(400, { code: "VALIDATION_ERROR", message: "A JSON request is required." });
  const chunks: Uint8Array[] = [];
  let size = 0;
  try {
    for (;;) {
      const { value, done } = await reader.read();
      if (done) break;
      size += value.length;
      if (size > 300000) {
        await reader.cancel();
        throw new ApiError(413, { code: "REQUEST_TOO_LARGE", message: "The request is too large." });
      }
      chunks.push(value);
    }
    return JSON.parse(Buffer.concat(chunks).toString());
  } catch (error) {
    if (error instanceof ApiError) throw error;
    throw new ApiError(400, { code: "VALIDATION_ERROR", message: "Invalid JSON request." });
  } finally {
    reader.releaseLock();
  }
}
export const json = (data: unknown, status = 200) =>
  Response.json(data, {
    status,
    headers: { "Cache-Control": "private, no-store", "X-Content-Type-Options": "nosniff" },
  });
export function errorJson(error: unknown) {
  return error instanceof ApiError
    ? json(error.data, error.status)
    : json({ code: "INTERNAL_ERROR", message: "The application could not complete the request." }, 500);
}
