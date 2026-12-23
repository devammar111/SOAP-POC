import { SaxesParser } from "saxes";
import { create } from "xmlbuilder2";
import type { XMLBuilder } from "xmlbuilder2/lib/interfaces";
import { shapes } from "./registry";
import operations from "./generated/definitions.json";
import type { Operation, Operations } from "./generated/contracts";
import { ApiError, faultStatus } from "./errors";

export const SOAP11 = "http://schemas.xmlsoap.org/soap/envelope/";
export const SOAP12 = "http://www.w3.org/2003/05/soap-envelope";
const ADDRESSING = "http://www.w3.org/2005/08/addressing";
const XSI = "http://www.w3.org/2001/XMLSchema-instance";
const FAULT = "urn:accounting:faults:v1";
export const LIMIT = 2_000_000;
interface Element {
  name: string;
  ns: string;
  text: string;
  nil: boolean;
  children: Element[];
}
const child = (element: Element, ns: string, name: string) =>
  element.children.find((x) => x.ns === ns && x.name === name);

export function xmlTree(xml: string): Element {
  if (Buffer.byteLength(xml) > LIMIT) throw Error("Oversized XML");
  const root: Element = { name: "", ns: "", text: "", nil: false, children: [] };
  const stack = [root];
  let count = 0;
  const parser = new SaxesParser({ xmlns: true });
  parser.on("doctype", () => {
    throw Error("Disallowed document type");
  });
  parser.on("error", (error) => {
    throw error;
  });
  parser.on("opentag", (tag) => {
    if (++count > 45000 || stack.length > 48) throw Error("Oversized XML structure");
    const node: Element = {
      name: tag.local,
      ns: tag.uri,
      text: "",
      children: [],
      nil: Object.values(tag.attributes).some(
        (a) => a.uri === XSI && a.local === "nil" && ["true", "1"].includes(a.value),
      ),
    };
    stack.at(-1)!.children.push(node);
    stack.push(node);
  });
  parser.on("closetag", () => {
    stack.pop();
  });
  const append = (text: string) => {
    stack.at(-1)!.text += text;
  };
  parser.on("text", append);
  parser.on("cdata", append);
  parser.write(xml).close();
  if (root.children.length !== 1) throw Error("Invalid XML document");
  return root.children[0];
}

function writeValue(node: XMLBuilder, type: string, value: unknown) {
  if (value === null || value === undefined) return;
  const shape = shapes[type];
  if (!shape) {
    node.txt(String(value));
    return;
  }
  for (const field of shape.fields) {
    const items = field.many ? value : [(value as Record<string, unknown>)[field.name]];
    if (!Array.isArray(items)) throw Error("Invalid XML collection");
    for (const item of items) {
      if (item !== null && item !== undefined)
        writeValue(node.ele(shape.ns, field.name), field.type, item);
    }
  }
}

export function envelope(op: Operation, input: unknown, url: URL, soap12: boolean, id: string) {
  const def = operations[op],
    ns = soap12 ? SOAP12 : SOAP11;
  const document = create({ version: "1.0", encoding: "UTF-8" });
  const root = document.ele(ns, "Envelope");
  if (soap12) {
    const head = root.ele(ns, "Header");
    head.ele(ADDRESSING, "Action").txt(def.action);
    head.ele(ADDRESSING, "MessageID").txt("urn:uuid:" + id);
    head.ele(ADDRESSING, "To").txt(url.href);
  }
  const request = root.ele(ns, "Body").ele(def.ns, op).ele(def.ns, def.inputElement);
  writeValue(request, def.input, input);
  return document.end();
}

function readValue(element: Element | undefined, type: string): unknown {
  if (!element || element.nil) return null;
  const shape = shapes[type];
  if (!shape) {
    if (type === "boolean") {
      if (!["true", "false", "1", "0"].includes(element.text)) throw Error("Invalid boolean");
      return element.text === "true" || element.text === "1";
    }
    if (type === "int") {
      if (!/^-?\d{1,10}$/.test(element.text)) throw Error("Invalid count");
      return Number(element.text);
    }
    if (type === "decimal" && !/^-?\d+(\.\d+)?$/.test(element.text)) throw Error("Invalid decimal");
    return element.text;
  }
  if (shape.fields.length === 1 && shape.fields[0].many) {
    const field = shape.fields[0];
    return element.children
      .filter((x) => x.name === field.name && x.ns === shape.ns)
      .map((x) => readValue(x, field.type));
  }
  return Object.fromEntries(
    shape.fields.map((field) => [
      field.name,
      readValue(child(element, shape.ns, field.name), field.type),
    ]),
  );
}

export function readReply<O extends Operation>(
  op: O,
  xml: string,
  correlation: string,
): Operations[O]["output"] {
  const root = xmlTree(xml);
  if (root.name !== "Envelope" || ![SOAP11, SOAP12].includes(root.ns))
    throw Error("Invalid SOAP envelope");
  const body = child(root, root.ns, "Body");
  if (!body) throw Error("Missing SOAP body");
  const fault = child(body, root.ns, "Fault");
  if (fault) {
    const detail = fault.children.find((x) => x.name === "detail" || x.name === "Detail");
    const typed = detail && child(detail, FAULT, "AccountingFault");
    if (!typed)
      throw new ApiError(502, {
        code: "SOAP_FAULT",
        message: "The accounting service rejected the request.",
        correlationId: correlation,
      });
    const parsed = readValue(typed, "AccountingFault") as {
      ErrorCode: string;
      Message: string;
      CorrelationId: string;
      ValidationErrors?: { Field: string; Messages: string[] }[];
    };
    throw new ApiError(faultStatus(parsed.ErrorCode), {
      code: parsed.ErrorCode,
      message: parsed.Message,
      correlationId: parsed.CorrelationId || correlation,
      fieldErrors: Object.fromEntries((parsed.ValidationErrors ?? []).map((e) => [e.Field, e.Messages])),
    });
  }
  const def = operations[op];
  const response = child(body, def.ns, op + "Response");
  const result = response && child(response, def.ns, def.outputElement);
  if (!result || result.nil) throw Error("Missing SOAP result");
  return readValue(result, def.output) as Operations[O]["output"];
}
