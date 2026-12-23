import { errorJson, inputJson, json, verifyCsrf, verifyOrigin } from "@/lib/auth/http";
import { requireSession } from "@/lib/session/store";
import { authOperations, isOperation } from "@/lib/soap/registry";
import { dispatch } from "@/lib/soap/dispatch";

export async function POST(request: Request, { params }: { params: Promise<{ operation: string }> }) {
  try {
    verifyOrigin(request);
    const { operation } = await params;
    if (!isOperation(operation) || authOperations.has(operation))
      return json({ code: "NOT_FOUND", message: "Unknown operation." }, 404);
    const session = await requireSession();
    verifyCsrf(request, session.csrf);
    return json(await dispatch(operation, await inputJson(request), session.token));
  } catch (error) {
    return errorJson(error);
  }
}
