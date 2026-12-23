export interface ErrorData {
  code: string;
  message: string;
  correlationId?: string;
  fieldErrors?: Record<string, string[]>;
}
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly data: ErrorData,
  ) {
    super(data.message);
  }
}
export function faultStatus(code: string) {
  if (code === "UNAUTHENTICATED") return 401;
  if (code === "FORBIDDEN") return 403;
  if (code === "RESOURCE_NOT_FOUND") return 404;
  if (code === "CONCURRENCY_CONFLICT" || code.startsWith("DUPLICATE_")) return 409;
  return code === "INTERNAL_SERVER_ERROR" ? 502 : 422;
}
