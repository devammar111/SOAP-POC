import "server-only";
import { createCipheriv, createDecipheriv, randomBytes } from "node:crypto";
import { createClient } from "redis";
import { cookies } from "next/headers";
import { env } from "@/lib/env";
import { soap } from "@/lib/soap/client";
import { ApiError } from "@/lib/soap/errors";
import type { TokenView } from "@/lib/soap/generated/contracts";
import type { Principal } from "@/lib/auth/permissions";
export const SESSION_COOKIE = "accounting_session";
const TTL = 60 * 60 * 24 * 7;
type Session = { token: TokenView; csrf: string };
const redisClient = () =>
  createClient({
    url: env().REDIS_URL,
    disableOfflineQueue: true,
    socket: { connectTimeout: 5000, reconnectStrategy: false },
  });
const redisGlobal = globalThis as typeof globalThis & {
  accountingRedis?: Promise<ReturnType<typeof redisClient>>;
};

export function connection() {
  if (!redisGlobal.accountingRedis) {
    const client = redisClient();
    client.on("error", () => {
      /* Redis errors are reported by the failing request. */
    });
    client.on("end", () => {
      delete redisGlobal.accountingRedis;
    });
    redisGlobal.accountingRedis = client
      .connect()
      .then(() => client)
      .catch((error) => {
        delete redisGlobal.accountingRedis;
        throw error;
      });
  }
  return redisGlobal.accountingRedis;
}
const key = (id: string) => "accounting:session:" + id;
const random = () => randomBytes(32).toString("hex");
function encrypt(value: Session, id: string) {
  const iv = randomBytes(12),
    cipher = createCipheriv("aes-256-gcm", Buffer.from(env().SESSION_SECRET, "hex"), iv);
  cipher.setAAD(Buffer.from(id));
  return Buffer.concat([
    iv,
    cipher.update(JSON.stringify(value)),
    cipher.final(),
    cipher.getAuthTag(),
  ]).toString("base64");
}
function decrypt(encoded: string, id: string): Session {
  const data = Buffer.from(encoded, "base64"),
    cipher = createDecipheriv(
      "aes-256-gcm",
      Buffer.from(env().SESSION_SECRET, "hex"),
      data.subarray(0, 12),
    );
  cipher.setAAD(Buffer.from(id));
  cipher.setAuthTag(data.subarray(-16));
  return JSON.parse(
    Buffer.concat([cipher.update(data.subarray(12, -16)), cipher.final()]).toString(),
  ) as Session;
}
export async function sessionId() {
  const id = (await cookies()).get(SESSION_COOKIE)?.value;
  return id && /^[a-f0-9]{64}$/.test(id) ? id : undefined;
}
async function setCookie(id: string, maxAge: number) {
  (await cookies()).set(SESSION_COOKIE, id, {
    httpOnly: true,
    secure: new URL(env().APP_URL).protocol === "https:",
    sameSite: "strict",
    maxAge,
    path: "/",
  });
}

export function publicSession(session: Session): { user: Principal; csrf: string } {
  const { UserId, OrganizationId, Username, Roles, Permissions } = session.token;
  return { user: { UserId, OrganizationId, Username, Roles, Permissions }, csrf: session.csrf };
}

export async function revoke(token: TokenView) {
  try {
    await soap("RevokeToken", { RefreshToken: token.RefreshToken }, token.AccessToken);
  } catch {
    /* The browser session is already removed. The upstream token expires independently. */
  }
}

export async function logout() {
  const id = await sessionId();
  await setCookie("", 0);
  if (!id) return;
  const data = await (await connection()).getDel(key(id));
  if (data) await revoke(decrypt(data, id).token);
}
export async function createSession(token: TokenView) {
  const id = random(),
    old = await sessionId(),
    redis = await connection();
  const session = { token, csrf: random() };
  await redis.set(key(id), encrypt(session, id), { expiration: { type: "EX", value: TTL } });
  await setCookie(id, TTL);
  if (old) {
    const data = await redis.getDel(key(old));
    if (data) await revoke(decrypt(data, old).token);
  }
  return publicSession(session);
}

const rotate = `
if redis.call('GET', KEYS[1]) ~= ARGV[1] or redis.call('GET', KEYS[2]) ~= ARGV[2] then return 0 end
redis.call('SET', KEYS[1], ARGV[3], 'KEEPTTL')
return 1`;
const remove = `
if redis.call('GET',KEYS[1]) == ARGV[1] then return redis.call('DEL',KEYS[1]) end
return 0`;

export async function requireSession(): Promise<Session> {
  const id = await sessionId();
  const missing = () => new ApiError(401, { code: "UNAUTHENTICATED", message: "Sign in to continue." });
  if (!id) throw missing();
  const redis = await connection(),
    name = key(id),
    lock = name + ":refresh";
  const lease = random(),
    timeout = env().SOAP_REQUEST_TIMEOUT_MS;
  const deadline = Date.now() + timeout + 7000;
  while (Date.now() < deadline) {
    const stored = await redis.get(name);
    if (!stored) throw missing();
    const session = decrypt(stored, id);
    if (Date.parse(session.token.ExpiresAt) > Date.now() + 20000) return session;
    if (
      await redis.set(lock, lease, {
        condition: "NX",
        expiration: { type: "PX", value: timeout + 5000 },
      })
    ) {
      try {
        if ((await redis.get(name)) !== stored) continue;
        const token = await soap("RefreshToken", { RefreshToken: session.token.RefreshToken });
        if (
          token.UserId !== session.token.UserId ||
          token.OrganizationId !== session.token.OrganizationId
        ) {
          await revoke(token);
          throw missing();
        }
        const updated = { ...session, token };
        const committed = await redis.eval(rotate, {
          keys: [name, lock],
          arguments: [stored, lease, encrypt(updated, id)],
        });
        if (committed !== 1) {
          await revoke(token);
          throw missing();
        }
        return updated;
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) {
          await redis.eval(remove, { keys: [name], arguments: [stored] });
          throw missing();
        }
        await redis.eval(remove, { keys: [name], arguments: [stored] });
        throw error;
      } finally {
        await redis.eval(remove, { keys: [lock], arguments: [lease] });
      }
    }
    await new Promise((resolve) => setTimeout(resolve, 120));
  }
  throw new ApiError(503, {
    code: "SESSION_BUSY",
    message: "Session refresh is in progress. Try again.",
  });
}
