# Architecture

The domain owns lifecycle rules and monetary invariants. Application commands enforce policy, tenant scope, idempotency and transaction boundaries.
 Infrastructure implements persistence, number allocation and identity. CoreWCF models XML contracts and delegates to MediatR.

```mermaid
flowchart LR
  Client[SOAP client] --> Presentation[Accounting.SoapApi]
  Presentation --> App[Accounting.Application]
  Presentation --> Infra[Accounting.Infrastructure]
  App --> Domain[Accounting.Domain]
  Infra --> App
  Infra --> PostgreSQL[(PostgreSQL)]
```

The presentation layer converts UUID and date strings in XML to typed inputs. JWT middleware validates the token and independently loads the
 membership and password security stamp. The CoreWCF message inspector enforces the operation's authentication and permissions before 
 invoking the service. ASP.NET Core authorization policies are evaluated in the application pipeline. The same policies can be evaluated for
 in-process callers that supply a trusted identity.

Application behaviors time and tag operations, authorize requests, validate input, and run applicable transactions. Write transactions acquire a
 PostgreSQL advisory lock scoped to the organization before reading mutable state. This serializes changes such as posting versus period closure.
 Voucher and invoice row versions add optimistic protection against stale clients. Ledger and report queries use read-only repeatable-read 
 transactions so details and totals reflect the same database snapshot. Database work and SOAP operations use request cancellation.

The same MediatR commands can be called by future REST or gRPC adapters. The identity adapter can validate an external Keycloak identity and
 resolve membership into the current operation identity. For asynchronous NATS JetStream integration, an outbox in the same PostgreSQL transaction
 can record committed events. Kubernetes deployment can reuse the health endpoints and externalize certificates, credentials and telemetry
 configuration.

## Voucher approval and posting

```mermaid
stateDiagram-v2
  [*] --> Draft
  Draft --> PendingApproval: Submit balanced voucher
  PendingApproval --> Approved: Different user approves
  PendingApproval --> Rejected: Different user rejects
  Approved --> Posted: Date and accounts validated; ledger appended
  Posted --> Reversed: Reversal posted to an open period
```

Draft updates and deletes require the current version. The original posted amounts and ledger lines remain in place when a dated reversing voucher
 posts.

## Invoice issuance

```mermaid
sequenceDiagram
  participant C as Creator
  participant F as Approver
  participant A as Application
  participant P as PostgreSQL
  C->>A: Create draft with items
  A->>P: Save server-calculated totals
  F->>A: Approve with current version
  F->>A: Issue with version and idempotency key
  A->>P: Begin transaction and validate mappings and period
  A->>P: Insert posted voucher and ledger; link issued invoice
  A->>P: Commit audit and idempotency record
```

## Payments and general ledger

```mermaid
flowchart TD
  A[Record payment] --> B[Lock organization and read invoice]
  B --> C[Validate cash or bank mapping and outstanding balance]
  C --> D[Generate receipt or payment voucher]
  D --> E[Validate open period and voucher balance]
  E --> F[Append one ledger row per voucher entry]
  F --> G[Update paid amount and invoice status]
  G --> H[Commit payment, ledger, audit and idempotency together]
```

Payment reversals use the original settlement account and original voucher lines. An invoice can be cancelled after payments are reversed,
 using a new voucher dated on or after those reversals.

## General ledger generation

```mermaid
flowchart LR
  V[Approved voucher or authorized source workflow] --> P[Validate balanced lines and open period]
  P --> L[Insert matching immutable ledger rows]
  L --> T[Run deferred database checks at commit]
  T --> R[Expose posted movements and balances]
  R --> X[Correct through a separate reversing voucher]
  X --> P
```

## Observability

Serilog records action names, correlation IDs, elapsed times and user and organization IDs where present. Logs roll daily with size and retention
 bounds. Configure `Logging__RollingFile__Enabled` and `Logging__RollingFile__Path` for the file sink. Optional Elasticsearch uses 
 `Elastic__Endpoint` and `Elastic__ApiKey`; provision the target data stream template and grant the ingestion key its required scope.
 OpenTelemetry emits ASP.NET Core traces, operation spans and a duration histogram, with optional OTLP export via `OTEL_EXPORTER_OTLP_ENDPOINT`
 . Logs and telemetry omit SOAP request bodies and authentication secrets. Business audit rows track sensitive status and permission changes 
 with safe subsets of data.
