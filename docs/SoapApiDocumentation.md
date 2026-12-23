# SOAP API

The default protocol is SOAP 1.1 over HTTP in Development and HTTPS in Production. Use POST, `Content-Type: text/xml; charset=utf-8` and the quoted action from the service WSDL. Each operation wraps a `request` element in the operation's namespace. Data members are in `urn:accounting:types:v1`. SOAP DTOs use ordered elements, decimal amounts, UTC time values and interoperable strings for UUIDs, dates and enum values. Dates use `yyyy-MM-dd`. Enum names are case-sensitive. Optional elements may be omitted or sent as `xsi:nil="true"` when the schema supports it.

The complete endpoint and operation index, captured WSDL files, HTTP examples with request and response XML, and Postman exports are under [SoapRequests](SoapRequests/README.md). Development metadata is available as `?wsdl` and `?singleWsdl`. Use a generated .NET proxy from `dotnet-svcutil` or a Java proxy from your JAX-WS implementation. Add the bearer token as an HTTP header using your client's transport extension.

## SOAP 1.2

`/soap/v1/LedgerService12.svc` uses SOAP 1.2 with WS-Addressing 1.0. Send `application/soap+xml; charset=utf-8` with a SOAP 1.2 envelope and `wsa:Action` and `wsa:To` headers. Use a unique `wsa:MessageID` for request-reply correlation. If the client also sets the MIME action parameter, it must match `wsa:Action`. The `LedgerService.svc` WSDL includes both bindings.

See the [SOAP 1.2 example](SoapRequests/Ledger/GetLedgerEntries.Soap12.http).

## Financial requests

Pass the current `ConcurrencyVersion` as `Version` when changing a voucher or invoice. When posting vouchers, issuing and cancelling invoices, recording payments or reversing documents, include a stable `IdempotencyKey` as part of the SOAP input. To retry an uncertain call, resend the original request fields and key. A successful replay returns the same result ID with its current resource state. Reusing a key with different input produces `DUPLICATE_TRANSACTION`.

Periods use inclusive dates. Page defaults to 1, page size to 50, and page size is capped at 200. The organization filter comes from the bearer identity. `GetOpeningBalance` and `GetClosingBalance` both return the complete balance slice, including opening, period debits and credits, and closing. `GetGeneralLedgerReport` includes balances across the full requested filter and a page of the corresponding entries.

## Faults

A handled accounting error is a SOAP fault with HTTP 500 and a detail of type `AccountingFault` in `urn:accounting:faults:v1`. Its ordered fields are `ErrorCode`, `Message`, `CorrelationId`, and `ValidationErrors`. For operation validation, validation errors contain a field and a list of messages. Use the error code for program decisions and the correlation ID to find server logs. The transport may return HTTP 413 for an oversized request, HTTP 426 when Production requires HTTPS, HTTP 429 for rate limiting, HTTP 504 for timeouts, or its own SOAP protocol fault if it cannot deserialize or route a message. Retain the correlation ID where provided.

| Code | Meaning |
|---|---|
| `VALIDATION_ERROR` | Invalid input, date, format or constraint |
| `UNAUTHENTICATED` | Missing, expired or invalid bearer credentials, login or refresh |
| `FORBIDDEN` | Caller lacks permission or is the document's creator |
| `RESOURCE_NOT_FOUND` | Resource is unavailable in the current organization |
| `DUPLICATE_RESOURCE` | Unique code or reference conflicts |
| `UNBALANCED_VOUCHER` | Fewer than two valid lines or unequal totals |
| `INVALID_ACCOUNT` | Account does not meet the posting or mapping requirements |
| `INVALID_VOUCHER_STATUS`, `INVALID_INVOICE_STATUS` | Operation is invalid for the document's current status |
| `ACCOUNTING_PERIOD_CLOSED` | No open period covers the date |
| `CONCURRENCY_CONFLICT` | Stale version or conflicting concurrent write |
| `DUPLICATE_TRANSACTION` | Already processed or an idempotency key conflicts |
| `PAYMENT_EXCEEDS_OUTSTANDING_AMOUNT` | Payment is more than the outstanding balance |
| `REQUEST_CANCELLED` | Operation was cancelled or timed out |
| `INTERNAL_SERVER_ERROR` | Unexpected error with a client-safe message |

Fault examples include [missing token](SoapRequests/Faults/AnonymousAccountRead.http), [permission denied](SoapRequests/Faults/ForbiddenCreateAccount.http) and [invalid credentials](SoapRequests/Faults/InvalidLogin.http). Messages are bounded to 1 MiB with reader quotas for depth, string length, array length and XML names. The SOAP text encoder uses a bounded XML dictionary reader.
