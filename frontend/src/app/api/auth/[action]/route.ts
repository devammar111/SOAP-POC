import { errorJson, inputJson, json, verifyCsrf, verifyOrigin } from "@/lib/auth/http";
import { createSession, logout, publicSession, requireSession } from "@/lib/session/store";
import { soap } from "@/lib/soap/client";
import { validateInput } from "@/lib/soap/dispatch";
import { ApiError } from "@/lib/soap/errors";

export async function GET(_request: Request, { params }: { params: Promise<{ action: string }> }) {
  const { action } = await params;
  if (action !== "session" && action !== "profile") return json({ code: "NOT_FOUND" }, 404);
  try {
    const session = await requireSession();
    return action === "profile"
      ? json(await soap("GetCurrentUser", {}, session.token.AccessToken))
      : json(publicSession(session));
  } catch (error) {
    return errorJson(error);
  }
}
export async function POST(request: Request, { params }: { params: Promise<{ action: string }> }) {
  try {
    verifyOrigin(request);
    const { action } = await params;
    if (action === "login")
      return json(
        await createSession(await soap("Login", validateInput("Login", await inputJson(request)))),
      );
    if (action === "logout") {
      try {
        verifyCsrf(request, (await requireSession()).csrf);
      } catch (error) {
        if (!(error instanceof ApiError) || error.status !== 401) throw error;
      }
      await logout();
      return json({ succeeded: true });
    }
    if (action === "change-password") {
      const { token, csrf } = await requireSession();
      verifyCsrf(request, csrf);
      await soap(
        "ChangePassword",
        validateInput("ChangePassword", await inputJson(request)),
        token.AccessToken,
      );
      await logout();
      return json({ succeeded: true });
    }
    return json({ code: "NOT_FOUND" }, 404);
  } catch (error) {
    return errorJson(error);
  }
}
