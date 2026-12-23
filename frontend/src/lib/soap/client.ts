import "server-only";
import { randomUUID } from "node:crypto";
import { envelope, LIMIT, readReply } from "./xml";
import definitions from "./generated/definitions.json";
import type { Operation, Operations } from "./generated/contracts";
import { ApiError } from "./errors";
import { env } from "@/lib/env";

async function limited(reply: Response) {
  const reader = reply.body?.getReader();
  if (!reader) return "";
  const chunks: Uint8Array[] = [];
  let bytes = 0;
  try {
    for (;;) {
      const chunk = await reader.read();
      if (chunk.done) break;
      bytes += chunk.value.length;
      if (bytes > LIMIT) {
        await reader.cancel();
        throw Error("Oversized response");
      }
      chunks.push(chunk.value);
    }
    return Buffer.concat(chunks).toString("utf8");
  } finally {
    reader.releaseLock();
  }
}

export async function soap<O extends Operation>(
  op: O,
  input: unknown,
  bearer?: string,
): Promise<Operations[O]["output"]> {
  const config = env(),
    definition = definitions[op];
  const alternate =
    config.SOAP_LEDGER_PROTOCOL === "1.2"
      ? "alternate" in definition
        ? definition.alternate
        : undefined
      : undefined;
  const protocol12 = Boolean(alternate);
  const url = new URL(alternate ?? definition.endpoint, config.SOAP_API_BASE_URL);
  const correlation = randomUUID(),
    controller = new AbortController();
  if (definition.permission !== "Anonymous" && !bearer)
    throw new ApiError(401, { code: "UNAUTHENTICATED", message: "Sign in to continue." });
  const timeout = setTimeout(() => controller.abort(), config.SOAP_REQUEST_TIMEOUT_MS);
  try {
    const response = await fetch(url, {
      method: "POST",
      redirect: "error",
      cache: "no-store",
      signal: controller.signal,
      headers: {
        "Content-Type": protocol12
          ? 'application/soap+xml; charset=utf-8; action="' + definition.action + '"'
          : "text/xml; charset=utf-8",
        ...(!protocol12 ? { SOAPAction: '"' + definition.action + '"' } : {}),
        "X-Correlation-ID": correlation,
        ...(bearer ? { Authorization: "Bearer " + bearer } : {}),
      },
      body: envelope(op, input, url, protocol12, correlation),
    });
    if (response.status === 401 || response.status === 403) {
      throw new ApiError(response.status, {
        code: response.status === 401 ? "UNAUTHENTICATED" : "FORBIDDEN",
        message: "The accounting service denied this request.",
        correlationId: correlation,
      });
    }
    const result = readReply(op, await limited(response), correlation);
    if (!response.ok) throw Error("Unexpected SOAP status");
    return result;
  } catch (error) {
    if (error instanceof ApiError) throw error;
    const timeout = controller.signal.aborted;
    throw new ApiError(timeout ? 504 : 502, {
      code: timeout ? "SOAP_TIMEOUT" : "SOAP_UNAVAILABLE",
      message: timeout
        ? "The accounting service timed out. Check the document before retrying a write."
        : "The accounting service could not complete the request.",
      correlationId: correlation,
    });
  } finally {
    clearTimeout(timeout);
  }
}
