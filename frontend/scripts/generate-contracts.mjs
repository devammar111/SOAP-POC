import { readFileSync, readdirSync, mkdirSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { SaxesParser } from "saxes";

const project = new URL("../../", import.meta.url);
const read = (path) => readFileSync(new URL(path, project), "utf8");
const xsd = "http://www.w3.org/2001/XMLSchema";
const wsdl = "http://schemas.xmlsoap.org/wsdl/";
const soap11 = "http://schemas.xmlsoap.org/wsdl/soap/";
const soap12 = "http://schemas.xmlsoap.org/wsdl/soap12/";

function parse(xml) {
  const root = { children: [] };
  const stack = [root];
  const parser = new SaxesParser({ xmlns: true });
  parser.on("doctype", () => {
    throw new Error("Unexpected doctype in WSDL");
  });
  parser.on("error", (error) => {
    throw error;
  });
  parser.on("opentag", ({ local, uri, attributes }) => {
    const item = {
      local,
      uri,
      children: [],
      attrs: Object.fromEntries(Object.values(attributes).map(({ name, value }) => [name, value])),
    };
    stack.at(-1).children.push(item);
    stack.push(item);
  });
  parser.on("closetag", () => stack.pop());
  parser.write(xml).close();
  return root.children[0];
}
const nodes = (root, ns, name) => root.children.filter((x) => x.uri === ns && x.local === name);
const child = (root, ns, name) => nodes(root, ns, name)[0];
const simple = (qname) => qname.split(":").at(-1);
const dto = Object.fromEntries(
  [
    ...read("src/Accounting.Application/DTOs/Contracts.cs").matchAll(
      /public sealed record (\w+)\(([\s\S]*?)\);/g,
    ),
  ].map(([, name, fields]) => [
    name,
    Object.fromEntries(
      fields.trim()
        ? fields.split(",").map((value) => {
            const [type, field] = value.trim().split(/\s+/);
            return [field, type];
          })
        : [],
    ),
  ]),
);
const enums = Object.fromEntries(
  [...read("src/Accounting.Domain/AccountingRules.cs").matchAll(/public enum (\w+) \{([^}]+)\}/g)].map(
    ([, name, body]) => [name, body.split(",").map((item) => item.trim().split(/\W/)[0])],
  ),
);
const roles = [
  ...read("src/Accounting.Application/Common/Security.cs").matchAll(
    /public const string \w+ = "(\w+)";/g,
  ),
].map((m) => m[1]);
const permissions = Object.fromEntries(
  [
    ...read("src/Accounting.SoapApi/Services/ServiceRegistry.cs").matchAll(/\["([^"]+)"\] = "([^"]+)"/g),
  ].map(([, a, p]) => [a, p]),
);
const definitions = {};
const shapes = {};
const capture = new URL("docs/SoapRequests/Wsdl/", project);
for (const file of readdirSync(capture).filter((name) => name.endsWith(".wsdl"))) {
  const doc = parse(readFileSync(new URL(file, capture), "utf8"));
  const schemas = nodes(child(doc, wsdl, "types"), xsd, "schema");
  for (const schema of schemas) {
    for (const type of nodes(schema, xsd, "complexType")) {
      const name = type.attrs.name;
      if (!name || shapes[name]) continue;
      const sequence = child(type, xsd, "sequence");
      if (!sequence && !dto[name]) continue;
      shapes[name] = {
        ns: schema.attrs.targetNamespace,
        fields: (sequence ? nodes(sequence, xsd, "element") : []).map((field) => {
          const fieldName = field.attrs.name;
          const cs = dto[name]?.[fieldName] ?? "";
          return {
            name: fieldName,
            type: simple(field.attrs.type),
            nullable: field.attrs.nillable === "true",
            many: field.attrs.maxOccurs === "unbounded",
            cs,
          };
        }),
      };
    }
  }
  const ns = doc.attrs.targetNamespace;
  const localSchema = schemas.find((s) => s.attrs.targetNamespace === ns);
  const binding = nodes(doc, wsdl, "binding").find((b) => child(b, soap11, "binding"));
  const service = child(doc, wsdl, "service");
  const addresses = nodes(service, wsdl, "port").flatMap((port) =>
    port.children.filter((x) => x.local === "address"),
  );
  const endpoint = new URL(addresses.find((a) => a.uri === soap11).attrs.location).pathname;
  const alternate = addresses.find((a) => a.uri === soap12);
  const getField = (name) => {
    const wrapper = nodes(localSchema, xsd, "element").find((x) => x.attrs.name === name);
    return child(child(child(wrapper, xsd, "complexType"), xsd, "sequence"), xsd, "element").attrs;
  };
  for (const model of nodes(binding, wsdl, "operation")) {
    const name = model.attrs.name;
    const action = child(model, soap11, "operation").attrs.soapAction;
    const input = getField(name),
      output = getField(name + "Response");
    if (
      !permissions[action] ||
      !shapes[input.type.split(":").at(-1)] ||
      !shapes[output.type.split(":").at(-1)]
    )
      throw new Error("Missing serializer, reader or permission for " + name);
    definitions[name] = {
      ns,
      action,
      endpoint,
      input: simple(input.type),
      output: simple(output.type),
      inputElement: input.name,
      outputElement: output.name,
      permission: permissions[action],
      ...(alternate ? { alternate: new URL(alternate.attrs.location).pathname } : {}),
    };
  }
}
const mapped = (type) => {
  const base = type.replace(/[?\[\]]/g, "");
  const t =
    base === "int"
      ? "number"
      : base === "decimal"
        ? "string"
        : base === "bool"
          ? "boolean"
          : enums[base] || dto[base]
            ? base
            : "string";
  return t + (type.endsWith("[]") ? "[]" : type.endsWith("?") ? " | null" : "");
};
const header = "// Generated from captured WSDLs, application DTOs and backend permission registry.\n";
const operationTypes = Object.entries(definitions);
const types = Object.entries(dto).map(([name, fields]) =>
  Object.keys(fields).length
    ? "export interface " +
      name +
      " {\n" +
      Object.entries(fields)
        .map(([field, t]) => "  " + field + ": " + mapped(t) + ";")
        .join("\n") +
      "\n}"
    : "export type " + name + " = Record<string, never>;",
);
const schema = [
  header,
  ...Object.entries(enums).map(
    ([name, values]) =>
      "export type " + name + " = " + values.map((x) => JSON.stringify(x)).join(" | ") + ";",
  ),
  ...types,
  "export interface Operations {",
  ...operationTypes.map(
    ([name, o]) =>
      "  " +
      name +
      ": { input: " +
      o.input +
      "; output: " +
      (o.output.startsWith("ArrayOf") ? o.output.slice(7) + "[]" : o.output) +
      " };",
  ),
  "}",
  "export type Operation = keyof Operations;",
].join("\n");
const dest = new URL("../src/lib/soap/generated/", import.meta.url);
mkdirSync(fileURLToPath(dest), { recursive: true });
writeFileSync(new URL("contracts.ts", dest), schema + "\n");
for (const [name, value] of Object.entries({
  shapes,
  definitions,
  operations: Object.fromEntries(
    Object.entries(definitions).map(([name, { input, output, permission }]) => [
      name,
      { input, output, permission },
    ]),
  ),
  enums,
  roles,
}))
  writeFileSync(new URL(name + ".json", dest), JSON.stringify(value, null, 2) + "\n");
console.log(
  "Generated " + operationTypes.length + " operations from " + readdirSync(capture).length + " WSDLs.",
);
