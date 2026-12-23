# Accounting SOAP API

A .NET 10 proof of concept for multi-organization double-entry accounting. It exposes SOAP 1.1 contracts for accounts, vouchers, invoices, payments, master data and posted financial reports. The ledger also exposes SOAP 1.2 with WS-Addressing 1.0. All monetary values are decimal and the base currency is PKR.

The repository has three parts:

| Component | Location | Default URL |
|---|---|---|
| SOAP API (ASP.NET Core + CoreWCF) | [src/](src/) | `http://localhost:8080` |
| PostgreSQL 17 database | Docker Compose `postgres` service | `localhost:5432` |
| Optional Next.js web workspace (BFF + Redis sessions) | [frontend/](frontend/) | `http://localhost:3000` |

## Quick start with Docker

1. Install Docker with a working Linux container engine.
2. Copy `.env.example` to `.env`. Set `POSTGRES_PASSWORD`, `JWT_SIGNING_KEY`, and `SEED_PASSWORD`. Use a random signing key of at least 32 bytes. The demo password must be at least 12 characters and include upper and lower case letters, a digit and a symbol. Prefer a PostgreSQL password without connection-string delimiters.
3. Run the following from this directory.

```bash
docker compose config --quiet
docker compose up --build
```

To also run the web frontend, set `FRONTEND_SESSION_SECRET` in `.env` to 64 hexadecimal characters, then enable the `frontend` profile:

```bash
node -e "console.log(require('node:crypto').randomBytes(32).toString('hex'))"
docker compose --profile frontend up -d --build --wait
```

Open `http://localhost:3000` and sign in with the demo organization ID and a seeded username and password (see [Login, roles and Postman](#login-roles-and-postman)). The [frontend README](frontend/README.md) covers running it without Docker, its environment variables, its architecture and its tests.

The default API listens at `http://localhost:8080`. Both API and database host ports bind to loopback. PostgreSQL data survives restarts in a named volume. The Development configuration applies pending migrations and seeds a demo organization. Set `DATABASE_MIGRATE=false` to manage migrations separately. Set `SEED_ENABLED=false` for a database that already has provisioned identities.

For optional Elasticsearch and Kibana, set `ELASTIC_ENDPOINT=http://elasticsearch:9200` and run `docker compose --profile observability up --build`. Kibana listens at `http://localhost:5601`. This profile uses an isolated local Elasticsearch service with security disabled and is for development.

## Local .NET development

Install the .NET 10 SDK and a supported PostgreSQL server. Create an empty development database and grant the development database owner privileges needed to create the `identity`, `accounting`, and `audit` schemas. Supply the connection and secrets from a secret provider or shell environment.

PowerShell setup, with the connection and password entered for the current session:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:8080'
$env:ConnectionStrings__Accounting = Read-Host 'PostgreSQL connection string' -MaskInput
$env:Jwt__SigningKey = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
$env:Seed__Password = Read-Host 'Development password for the sample accounts' -MaskInput
$env:Seed__Enabled = 'true'

dotnet restore
dotnet tool restore
dotnet ef database update --project src/Accounting.Infrastructure --startup-project src/Accounting.SoapApi
dotnet build
dotnet run --project src/Accounting.SoapApi
```

`Read-Host -MaskInput` requires PowerShell 7. The equivalent environment variables also work in Bash. Set `Seed__Passwords__<Role>` to assign each development account a separate password. Set `Seed__FinancialData=false` to seed the demo chart, users, parties and periods only.

Create or review migrations with the pinned EF CLI.

```bash
dotnet ef migrations add NameOfChange --project src/Accounting.Infrastructure --startup-project src/Accounting.SoapApi --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project src/Accounting.Infrastructure --startup-project src/Accounting.SoapApi
dotnet ef database update --project src/Accounting.Infrastructure --startup-project src/Accounting.SoapApi
```

## Services and WSDL

The SOAP 1.1 endpoint is `http://localhost:8080/soap/v1/<Name>Service.svc` for each of these service names.

| Service | Contract namespace suffix | Operations |
|---|---|---|
| Auth | auth | Login, token refresh and revocation, password change and current user |
| UserManagement | users | Tenant users and role assignments |
| Organization | organizations | Organizations, settings and account mappings |
| Account | accounts | Chart of accounts |
| Voucher | vouchers | Drafts, approvals, posting and reversal |
| Ledger | ledger | Ledger entries, balances and trial balance |
| Invoice | invoices | Sales and purchase invoices |
| Payment | payments | Receipts, disbursements and payment reversals |
| Customer | customers | Customer master data |
| Supplier | suppliers | Supplier master data |
| AccountingPeriod | periods | Accounting periods and close state |
| Report | reports | Financial statements, aging and party statements |

Development WSDL is available at each SOAP 1.1 endpoint with `?wsdl` or `?singleWsdl`, for example `http://localhost:8080/soap/v1/AuthService.svc?singleWsdl`. Use `/soap/v1/LedgerService12.svc` for SOAP 1.2. Liveness and database readiness are at `/health/live` and `/health/ready`.

## Login, roles and Postman

Log in with one of `superadmin`, `admin`, `accountant`, `financemanager`, `auditor` or `viewer`. The demo organization ID is `11111111-1111-4111-8111-111111111111`. The password comes from your seed configuration. Send the returned access token in the HTTP header `Authorization: Bearer ACCESS_TOKEN`. Refresh using the current refresh token and replace it with the new one after each refresh.

Import the [Postman collection](docs/SoapRequests/Accounting.postman_collection.json) and [development environment](docs/SoapRequests/Accounting.postman_environment.json). Set the environment's local `password` and select the username. Login and refresh capture both tokens. The collection includes the HTTP XML contract and example response for each operation. Fill the entity IDs and dates for workflows that use existing records. Use a separate approver login to approve vouchers or invoices. Review the [authorization matrix](docs/Authentication.md) for role permissions.

Examples for [Login](docs/SoapRequests/Auth/Login.http), [GetAccounts](docs/SoapRequests/Account/GetAccounts.http) and every other operation are in [SOAP requests](docs/SoapRequests/README.md).

## Accounting examples

- Owner capital of PKR 10,000 debits Cash and credits Owner Capital.
- A PKR 1,000 sales invoice with 18% tax debits Accounts Receivable 1,180, credits Sales Revenue 1,000 and credits Output Tax Payable 180.
- A PKR 500 collection debits Cash 500 and credits Accounts Receivable 500. The invoice remains partially paid with PKR 680 outstanding.
- A PKR 500 purchase with 18% tax debits Operating Expense 500 and Recoverable Input Tax 90, and credits Accounts Payable 590.

The demo seeder uses the same MediatR posting workflows for these documents. See [Accounting concepts](docs/AccountingConcepts.md) for normal balances and report formulas.

## Structure and packages

```text
src/Accounting.Domain          Entities, lifecycle rules and monetary invariants
src/Accounting.Application     MediatR commands, queries, policies and accounting workflows
src/Accounting.Infrastructure  EF Core, Npgsql, Identity, transactions and migrations
src/Accounting.SoapApi         ASP.NET Core host, CoreWCF, JWT and telemetry
tests/Accounting.UnitTests
tests/Accounting.IntegrationTests
frontend/                      Next.js 16 workspace and BFF that calls the SOAP API
docs/                          Architecture, database, API and contract examples
docs/SoapRequests/             .http examples, responses, WSDLs and Postman collection
```

Central package versions are in [Directory.Packages.props](Directory.Packages.props). Main versions are CoreWCF 1.9.2, ASP.NET Core Identity and JWT Bearer 10.0.15, EF Core 10.0.15, Npgsql EF provider 10.0.4, MediatR 15.0.0, FluentValidation 12.2.0, Serilog.AspNetCore 10.0.0, OpenTelemetry 1.21.0, xUnit v3 4.0.3 and Testcontainers 4.17.0. Review the MediatR licensing terms for your use and configure `MediatR__LicenseKey` when applicable.

## Verification

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
docker compose config --quiet
```

For the frontend, run `npm run lint`, `npm run typecheck`, `npm run test` and `npm run build` from `frontend/`. The Playwright end-to-end suite is described in the [frontend README](frontend/README.md#test).

The integration suite uses a real, disposable PostgreSQL Testcontainer by default. It sends raw SOAP over a loopback Kestrel listener and checks JWT validation, tenant scoping, XML faults, transactions, WSDL and SOAP 1.2. If Docker is unavailable, provide `ACCOUNTING_TEST_POSTGRES` with a connection to a PostgreSQL maintenance database such as `postgres`, using credentials that can create a database. The suite creates and cleans up a database named `accounting_it_<uuid>`.

Docker Desktop verification passed for the API, PostgreSQL, Elasticsearch and Kibana. All 23 tests passed with `ACCOUNTING_TEST_POSTGRES` unset, using the default PostgreSQL Testcontainers path. The deployed API applied both migrations, seeded the demo ledger, served all 12 WSDLs, accepted authenticated SOAP 1.1 and SOAP 1.2 calls, and produced reconciling financial reports. Application logs arrived in the Elasticsearch data stream.

## Deployment scope

Use a dedicated PostgreSQL migration identity and a separate restricted runtime identity. Review generated migration SQL before applying it. Configure a trusted TLS certificate for Kestrel, for example through `ASPNETCORE_URLS=https://+:8443` and `ASPNETCORE_Kestrel__Certificates__Default__Path` and `...__Password`. Use end-to-end HTTPS for SOAP in Production. WSDL and demo seeding are Development-only. Set JWT, database, logging and OTLP configuration from secret providers and runtime configuration. Restrict management and health exposure at the network boundary. Before onboarding users, provision a first organization owner with `--provision-owner` as described in [Authentication](docs/Authentication.md).

This POC uses a single currency, tenant-scoped role grants, whole-document reversals, a single mapped cash account and bank account per organization, and no automated fiscal year-end close. Invoice items use a supplied tax rate and ledger account. Inventory quantities, FX, statutory tax, bank reconciliation and multi-entity consolidation are outside its scope. Financial reports return XML with paged entries where applicable.

## Further documentation

| Document | Covers |
|---|---|
| [Architecture](docs/Architecture.md) | Voucher, invoice and payment workflows, ledger generation and observability |
| [Database design](docs/DatabaseDesign.md) | Schemas, tables and integrity rules |
| [SOAP API guide](docs/SoapApiDocumentation.md) | Operations, SOAP 1.2, financial requests and faults |
| [Authentication](docs/Authentication.md) | Authorization matrix, configuration and initial owner provisioning |
| [Accounting concepts](docs/AccountingConcepts.md) | Normal balances, report formulas and the development chart of accounts |
| [SOAP requests](docs/SoapRequests/README.md) | Request and response examples for every operation |
| [Frontend](frontend/README.md) and [SOAP mapping](frontend/SOAP-Mapping.md) | Web workspace setup and how screens map to SOAP operations |
