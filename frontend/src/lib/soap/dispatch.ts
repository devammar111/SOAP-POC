import "server-only";
import { operations } from "./registry";
import type { Operation, Operations } from "./generated/contracts";
import { soap } from "./client";
import { hasPermission } from "@/lib/auth/permissions";
import { schemaFor } from "@/lib/validation/contracts";
import { ApiError } from "./errors";

export function validateInput(op: Operation, input: unknown) {
  const parsed = schemaFor(operations[op].input).safeParse(input);
  if (!parsed.success) {
    const errors: Record<string, string[]> = {};
    for (const issue of parsed.error.issues) {
      const path = issue.path.join(".") || "_";
      (errors[path] ??= []).push(issue.message);
    }
    throw new ApiError(422, {
      code: "VALIDATION_ERROR",
      message: "Check the supplied fields.",
      fieldErrors: errors,
    });
  }
  return parsed.data;
}
export async function dispatch<O extends Operation>(
  op: O,
  input: unknown,
  token: Operations["Login"]["output"],
): Promise<Operations[O]["output"]> {
  if (!hasPermission(token, operations[op].permission))
    throw new ApiError(403, {
      code: "FORBIDDEN",
      message: "Your organization role cannot perform this operation.",
    });
  return soap(op, validateInput(op, input), token.AccessToken);
}
