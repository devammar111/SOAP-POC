import { z, type ZodType } from "zod";
import { shapes, enums, roles, type Field } from "@/lib/soap/registry";

export const amount = z
  .string()
  .regex(/^\d{1,15}(\.\d{1,4})?$/, "Use up to 15 whole digits and 4 decimal places.");
const cache = new Map<string, ZodType>();
export function fieldSchema(field: Field): ZodType {
  const cs = field.cs.replace(/[?\[\]]/g, "");
  const nested = shapes[field.type];
  let schema: ZodType;
  if (nested) schema = schemaFor(field.type);
  else if (enums[cs]) schema = z.enum(enums[cs]);
  else if (cs === "Guid")
    schema = z
      .guid()
      .refine((value) => value !== "00000000-0000-0000-0000-000000000000", "Select a record.");
  else if (cs === "DateOnly") schema = z.iso.date();
  else if (field.type === "decimal") schema = amount;
  else if (field.type === "boolean") schema = z.boolean();
  else if (field.type === "int")
    schema = z
      .int()
      .min(0)
      .max(field.name === "PageSize" ? 200 : 100000);
  else if (field.name === "string") schema = z.string().max(300);
  else
    schema = z
      .string()
      .max(
        /password/i.test(field.name)
          ? 512
          : field.name === "Description" || field.name === "Notes"
            ? 1000
            : 300,
      );
  if (field.many) schema = z.array(schema).max(500);
  if (field.cs.endsWith("?") || field.name === "Page" || field.name === "PageSize")
    return schema.nullish();
  return schema;
}
export function schemaFor(name: string): ZodType {
  const existing = cache.get(name);
  if (existing) return existing;
  const shape = shapes[name];
  if (!shape) throw Error("Unknown contract");
  const array = shape.fields.length === 1 && shape.fields[0].many;
  const schema = array
    ? name === "ArrayOfstring"
      ? z.array(z.enum(roles)).min(1).max(roles.length)
      : fieldSchema(shape.fields[0])
    : z.strictObject(Object.fromEntries(shape.fields.map((f) => [f.name, fieldSchema(f)])));
  cache.set(name, schema);
  return schema;
}
