import { AlertCircle, Inbox } from "lucide-react";
import { ApiError } from "@/lib/soap/errors";
import type { ReactNode } from "react";
export function ErrorState({ error, action }: { error: unknown; action?: ReactNode }) {
  const details = error instanceof ApiError ? error.data : undefined;
  return (
    <div className="state error-state" role="alert">
      <AlertCircle size={19} />
      <div>
        <strong>{details?.message ?? "The request could not be completed."}</strong>
        {details?.correlationId && <small>Correlation ID {details.correlationId}</small>}
        {details?.code === "CONCURRENCY_CONFLICT" && (
          <small>Reload the document and review the latest version.</small>
        )}
        {details?.fieldErrors && (
          <ul>
            {Object.entries(details.fieldErrors).map(([field, errors]) => (
              <li key={field}>
                {field} {errors.join(" ")}
              </li>
            ))}
          </ul>
        )}
        {action}
      </div>
    </div>
  );
}
export function Empty({ children = "No records match the current filters." }: { children?: ReactNode }) {
  return (
    <div className="state empty-state">
      <Inbox size={24} />
      {children}
    </div>
  );
}
export function Skeleton() {
  return (
    <div className="skeleton-stack" role="status" aria-label="Loading">
      <i />
      <i />
      <i />
    </div>
  );
}
