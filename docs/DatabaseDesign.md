# Database design

EF Core Code First uses schema-qualified PostgreSQL tables. The `InitialAccounting` migration creates the schema and indexes. `FinancialIntegrity` adds triggers and deferred accounting constraints. The migration history table is `accounting.__EFMigrationsHistory`.

| Schema | Tables |
|---|---|
| `identity` | Users, Roles, UserRoles, UserClaims, RoleClaims, UserLogins, UserTokens, OrganizationMemberships, RefreshTokens |
| `accounting` | Organizations, Accounts, Customers, Suppliers, AccountingPeriods, AccountingSettings, AccountMappings, Vouchers, VoucherEntries, LedgerEntries, Invoices, InvoiceItems, Payments, DocumentSequences, IdempotencyRecords |
| `audit` | AuditLogs |

```mermaid
erDiagram
    ORGANIZATION ||--o{ MEMBERSHIP : governs
    USER ||--o{ MEMBERSHIP : holds
    USER ||--o{ REFRESH_TOKEN : rotates
    ORGANIZATION ||--o{ ACCOUNT : owns
    ORGANIZATION ||--o{ PERIOD : defines
    ORGANIZATION ||--o{ AUDIT_LOG : records
    ORGANIZATION ||--o| SETTINGS : configures
    ACCOUNT ||--o{ ACCOUNT_MAPPING : designates
    ACCOUNT o|--o{ ACCOUNT : parents
    CUSTOMER o|--o{ INVOICE : receives
    SUPPLIER o|--o{ INVOICE : sends
    INVOICE ||--|{ INVOICE_ITEM : contains
    INVOICE ||--o{ PAYMENT : settles
    VOUCHER o|--o| INVOICE : issues
    VOUCHER ||--o| PAYMENT : records
    VOUCHER ||--o{ VOUCHER_ENTRY : contains
    ACCOUNT ||--o{ VOUCHER_ENTRY : references
    VOUCHER_ENTRY ||--o| LEDGER_ENTRY : generates
    VOUCHER o|--o| VOUCHER : reverses
```

Named EF Core filters apply `OrganizationIsolation` to accounting tables and `SoftDeletion` to eligible master records. Authentication looks up one explicitly named organization across scopes and continues to apply its soft-deletion filter. Composite tenant foreign keys prevent one tenant's invoices, voucher lines and account relationships from pointing to another tenant. Account and counterparty codes remain reserved after soft deletion. Deleting a draft explicitly removes its lines.

Document sequences use a PostgreSQL upsert with `RETURNING` for each organization and document type in the enclosing transaction. Voucher and invoice versions are UUID concurrency tokens. An operation idempotency row stores its payload hash and result ID under the organization, operation and key. Unique indexes also constrain voucher number, reversal parent, invoice issue linkage, ledger voucher-line linkage and payment reference. Amount and sign checks use PostgreSQL numeric constraints.

Deferred ledger constraints validate that every posted voucher has the expected balanced entries, and that each ledger row matches its source. Append-only triggers protect ledger and audit rows. Triggers guard posted voucher contents, issued invoice contents and payment reversals. The application uses UTC timestamps for audit and PostgreSQL `date` columns for accounting dates.

Migration permissions need schema and trigger creation. Runtime permissions should allow only the operations the application requires and should exclude table ownership and trigger bypass. The POC scopes access through its application identity, filters and relationships. Production database isolation and operational audit export can add defense in depth.
