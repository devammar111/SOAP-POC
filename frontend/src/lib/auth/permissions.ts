export interface Principal {
  UserId: string;
  OrganizationId: string;
  Username: string;
  Roles: string[];
  Permissions: string[];
}
export const hasRole = (user: Principal, role: string) => user.Roles.includes(role);
export const hasPermission = (user: Principal, permission: string) =>
  permission === "Authenticated" || user.Permissions.includes(permission);
export const hasAnyPermission = (user: Principal, permissions: string[]) =>
  permissions.some((p) => hasPermission(user, p));
export const hasAllPermissions = (user: Principal, permissions: string[]) =>
  permissions.every((p) => hasPermission(user, p));
