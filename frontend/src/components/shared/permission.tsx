"use client";
import type { ComponentProps, ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { useSession } from "@/providers/accounting";
import { hasPermission } from "@/lib/auth/permissions";
export function PermissionGuard({
  permission,
  children,
  fallback = null,
}: {
  permission: string;
  children: ReactNode;
  fallback?: ReactNode;
}) {
  const { user } = useSession();
  return hasPermission(user, permission) ? children : fallback;
}
export function AuthorizedButton({
  permission,
  ...props
}: ComponentProps<typeof Button> & { permission: string }) {
  return (
    <PermissionGuard permission={permission}>
      <Button {...props} />
    </PermissionGuard>
  );
}
