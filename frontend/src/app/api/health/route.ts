import { connection } from "@/lib/session/store";
import { env } from "@/lib/env";
import { json } from "@/lib/auth/http";
export async function GET() {
  try {
    const ready = await Promise.all([
      (await connection()).ping(),
      fetch(new URL("/health/ready", env().SOAP_API_BASE_URL), {
        cache: "no-store",
        signal: AbortSignal.timeout(2500),
      }),
    ]);
    return json(
      { status: ready[0] === "PONG" && ready[1].ok ? "healthy" : "unavailable" },
      ready[0] === "PONG" && ready[1].ok ? 200 : 503,
    );
  } catch {
    return json({ status: "unavailable" }, 503);
  }
}
