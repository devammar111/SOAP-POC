# Authentication and authorization

Login accepts username or email, password, and organization ID. ASP.NET Core Identity hashes passwords and applies account lockout after five failed attempts for a valid membership. The authentication endpoint also rate-limits login and refresh by client IP. The token response includes the JWT, one-use refresh token, expiration in UTC, user and organization identifiers, roles and permissions.

```mermaid
sequenceDiagram
    participant Client
    participant ASP as ASP.NET Core
    participant WCF as CoreWCF inspector
    participant App as MediatR pipeline
    participant PG as PostgreSQL
    Client->>ASP: SOAP Login
    ASP->>WCF: Apply anonymous action allowlist
    WCF->>App: Login command
    App->>PG: Validate membership and password; persist refresh digest
    App-->>Client: Access and refresh tokens
    Client->>ASP: SOAP operation with HTTP bearer token
    ASP->>PG: Verify current organization membership and security stamp
    ASP->>WCF: Bind validated caller
    WCF->>App: Check operation permission and dispatch
    App->>PG: Evaluate policy and run tenant-filtered operation
    App-->>Client: Response or AccountingFault
```

JWTs require a valid HS256 signature, issuer, audience and unexpired lifetime. The server rechecks tenant membership and role claims against PostgreSQL on authenticated requests. Credentials passed on requests do not supply authority. All business queries inherit tenant scope from the request's verified identity. `SuperAdmin` grants operate within the active organization. Its organization creation action grants the caller membership in the new organization. Log in to the new organization for its subsequent operations.

Only Login and RefreshToken are anonymous SOAP operations. Infrastructure health endpoints and development WSDL are public in the default host configuration. Authentication faults use HTTP 500 and `UNAUTHENTICATED`; permission failures use HTTP 500 and `FORBIDDEN`. A request for another organization's entity by ID returns `RESOURCE_NOT_FOUND`. TLS enforcement and HTTP limits can reject requests at the transport layer.

Refresh tokens are random 48-byte values. PostgreSQL stores their SHA-256 digests, expiry, revocation and password security stamp. Refresh invalidates the presented token in the same transaction that saves its replacement. RevokeToken accepts a refresh token owned by the current user in their current organization. Logout or revocation invalidates the refresh token. Access tokens continue until expiration unless the password, membership or roles change. Concurrent refresh calls with the same token produce one success.

## Authorization matrix

Roles assigned to a membership combine their permissions. An Admin can manage ordinary members. Only SuperAdmin can assign or change Admin and SuperAdmin membership. A user cannot change their own membership, and creators cannot approve their own vouchers or invoices even if they have the approval permission.

| Capability and permission | SuperAdmin | Admin | Accountant | FinanceManager | Auditor | Viewer |
|---|---:|---:|---:|---:|---:|---:|
| Accounts, vouchers, ledger, invoices, payments, reports, parties, periods and settings read | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Account create and update | ✓ | ✓ | ✓ | | | |
| Account delete | ✓ | ✓ | | | | |
| Voucher and invoice draft create, update and delete | ✓ | ✓ | ✓ | | | |
| Voucher submit | ✓ | ✓ | ✓ | | | |
| Voucher approve, reject, post and reverse | ✓ | ✓ | | ✓ | | |
| Invoice approve, issue and cancel | ✓ | ✓ | | ✓ | | |
| Payment record | ✓ | ✓ | ✓ | ✓ | | |
| Payment reverse | ✓ | ✓ | | ✓ | | |
| Customer and supplier management | ✓ | ✓ | ✓ | | | |
| Accounting period management | ✓ | ✓ | | ✓ | | |
| Users read and manage | ✓ | ✓ | | | | |
| Current organization and settings management | ✓ | ✓ | | | | |
| New organization creation | ✓ | | | | | |
| Reports.Export permission | ✓ | ✓ | | ✓ | ✓ | |

`Reports.Export` is available in role grants for a future export endpoint. The current SOAP report operations require `Reports.Read`. Automatic invoice and payment vouchers use the permission of the originating workflow. Invoice issuance still requires its distinct approver.

## Configuration and initial owner

Supply `Jwt__SigningKey` from a secret provider with at least 32 random bytes. Configure `Jwt__Issuer`, `Jwt__Audience`, `Jwt__AccessMinutes` and `Jwt__RefreshDays`. The default lifetimes are 15 minutes and 14 days. Plan signing-key rotation with client reauthentication. Configure `Security__AuthRequestsPerMinute` to control the host's IP-based login and refresh limit. Share or enforce rate limits at a trusted gateway for multiple replicas.

In Development, enable `Seed__Enabled` and supply `Seed__Password` or per-role passwords to provision the demo users. In a deployment, apply the migrations and provide the normal JWT and database configuration, then set `ProvisionOwner__OrganizationName`, `ProvisionOwner__Username`, `ProvisionOwner__Email` and a secret `ProvisionOwner__Password`. Run the following once from an authorized operator environment.

```bash
dotnet run --project src/Accounting.SoapApi -- --provision-owner
```

The command creates a new tenant and first owner transactionally and prints the organization ID for login. Use a new username and email for each such bootstrap. Remove the provisioning password from the environment afterward.
