import definitions from "./generated/operations.json";
import fields from "./generated/shapes.json";
import values from "./generated/enums.json";
import roleNames from "./generated/roles.json";
import type { Operation } from "./generated/contracts";

export interface Field {
  name: string;
  type: string;
  nullable: boolean;
  many: boolean;
  cs: string;
}
export interface Shape {
  ns: string;
  fields: Field[];
}
export const shapes: Record<string, Shape> = fields;
export const enums: Record<string, string[]> = values;
export const roles = roleNames;
export const operations: Record<Operation, { input: string; output: string; permission: string }> =
  definitions;
export function isOperation(name: string): name is Operation {
  return Object.hasOwn(operations, name);
}
export const authOperations = new Set<Operation>([
  "Login",
  "RefreshToken",
  "RevokeToken",
  "ChangePassword",
  "GetCurrentUser",
]);
