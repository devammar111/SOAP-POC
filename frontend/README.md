# Accounting Workspace

A Next.js frontend for the Accounting SOAP API in this repository. It includes financial dashboards, document workflows, master data, user administration and printable reports. All operational data comes from the existing SOAP service.

## Run with Docker

Work from the repository root. Configure the backend's existing `.env` first. Add a 32-byte hexadecimal secret to the root `.env` as `FRONTEND_SESSION_SECRET`.

```bash
node -e "console.log(require('node:crypto').randomBytes(32).toString('hex'))"
docker compose --profile frontend config --quiet
docker compose --profile frontend up -d --build --wait
```

Open [http://localhost:3000](http://localhost:3000). On a seeded development stack, sign in with your organization ID and the username and password configured in the backend. The frontend health check is `/api/health`.

Choose `FRONTEND_PORT` and `FRONTEND_APP_URL` together if using a different port. The frontend profile adds one loopback listener and an internal Redis network. Existing backend-only Compose commands continue to work. The frontend calls `http://api:8080` within the development Compose network. Redis is reachable only on its session network and uses an append-only data volume. Existing PostgreSQL services and volumes retain their original configuration.

## Run without the frontend container

Start the .NET SOAP API and provide a Redis instance. Copy `.env.example` to `.env.local` inside `frontend`, populate the session secret, and run:

```bash
npm ci
npm run dev
```

Use a supported Node.js LTS release, preferably Node 26. Verification used Node 26.13.1 on the host. The lockfile pins Next.js 16.5.0, React 19.3.1, Tailwind CSS 4.3.5, decimal.js 10.6.0 and the rest of the stack. The interface uses the shadcn/ui Radix Slot and Dialog pattern, Lucide icons, TanStack Query and Table, React Hook Form, Zod, Zustand, Recharts and Sonner. SOAP XML uses xmlbuilder2 and a namespace-aware SAX parser.

| Variable | Purpose |
|---|---|
| `APP_URL` | Public origin for browser requests and CSRF checks |
| `SOAP_API_BASE_URL` | Server-only SOAP base URL |
| `SOAP_REQUEST_TIMEOUT_MS` | SOAP timeout in milliseconds |
| `SOAP_LEDGER_PROTOCOL` | SOAP `1.1` or `1.2` for ledger operations |
| `ALLOW_INSECURE_SOAP` | Enable plain HTTP inside the development network |
| `SESSION_SECRET` | Shared 64-character hexadecimal encryption key across frontend instances |
| `REDIS_URL` | Redis session transport using `redis:` or `rediss:` |

For deployed environments use HTTPS for the frontend and SOAP origin. Use a private Redis instance with authenticated encrypted transport. A stable shared session key and Redis store let frontend instances use the same sessions. Rotating the session key requires users to sign in again. Use ingress rate limits and forward requests according to the configured public origin.

## Architecture and data flow

`src/app` holds the App Router pages, proxy and route handlers. `src/features` contains the dashboard, accounting workspace, forms, reports and profile. `src/components` contains layout, reusable controls and tables. The BFF transport, schemas and session code are under `src/lib`.

The browser sends typed JSON to same-origin Route Handlers. These authenticate sessions, check CSRF and permissions, validate the exact operation inputs, and call only entries from the generated SOAP registry. The SOAP client handles namespaces, timeouts, bounded XML, correlation IDs and typed faults. Run `npm run contracts:generate` after refreshing the captured WSDLs and backend DTOs. Money and accounting dates travel as strings. Charts convert values to numbers for graph coordinates. Invoice estimates use decimal arithmetic and the backend's four-place rounding. Backend responses remain authoritative for totals.

The browser holds an opaque HttpOnly, SameSite=Strict session cookie. HTTPS deployments set Secure. Redis session payloads are encrypted and authenticated, with a seven-day frontend lifetime. Refresh acquires a per-session Redis lease, waits for other workers, and commits a new token only while the original session and lock still match. The UI obtains organization scope and permissions from the session, and the backend independently enforces them on each call. Organization switching uses a new login to the requested tenant and fully reloads the workspace. Writes use explicit same-origin and session CSRF checks. Financial writes use stable per-dialog idempotency keys where supported and receive no automatic retry.

```mermaid
sequenceDiagram
    participant B as Browser
    participant N as Next.js BFF
    participant R as Redis
    participant S as SOAP API
    B->>N: Login with organization and credentials
    N->>S: SOAP Login
    S-->>N: JWT, refresh token and effective grants
    N->>R: Encrypt and store session
    N-->>B: Opaque cookie, profile and CSRF token
    B->>N: Authorized JSON operation
    N->>R: Load session and verify CSRF
    alt Access token nearing expiry
      N->>R: Take per-session refresh lease
      N->>S: SOAP RefreshToken
      S-->>N: Rotated credentials
      N->>R: Commit rotation by compare and set
    end
    N->>S: Allowlisted SOAP operation with JWT
    S-->>N: Result or typed SOAP fault
    N-->>B: JSON result or safe error
```

```mermaid
sequenceDiagram
    participant A as Accountant
    participant F as FinanceManager
    participant B as BFF
    participant S as SOAP API
    A->>B: Save draft and submit journal
    B->>S: CreateVoucher and SubmitVoucherForApproval
    F->>B: Approve and post journal
    B->>S: ApproveVoucher and PostVoucher
    A->>B: Save draft sales invoice
    B->>S: CreateInvoice
    F->>B: Approve and issue invoice
    B->>S: ApproveInvoice and IssueInvoice
    A->>B: Confirm partial receipt
    B->>S: RecordPayment with idempotency key
    S-->>B: Posted payment and voucher linkage
```

## Test

```bash
npm run lint
npm run typecheck
npm run build
npm run test
npm audit
```

Vitest exercises XML against captured success and fault responses, schema validation, permission-based controls and accounting arithmetic. For browser tests set strong disposable values for `E2E_DB_PASSWORD`, `E2E_JWT_KEY`, `E2E_SESSION_SECRET` and `E2E_PASSWORD` in your shell. From `frontend` run:

```bash
npx playwright install chromium
docker compose -p accounting-frontend-e2e -f compose.e2e.yml up -d --build --wait
npm run test:e2e
docker compose -p accounting-frontend-e2e -f compose.e2e.yml down
```

The test project uses PostgreSQL tmpfs, separate Redis and SOAP containers, and frontend port 3100. Its Playwright suite exercises a browser login and an organization created for the PKR 50,000 invoice and PKR 20,000 payment scenario. Keep the same shell variables for Compose teardown.

If sign-in fails, verify `/api/health`, confirm that the backend organization and user exist, and match the browser host to `APP_URL`. Use the SOAP correlation ID shown in the error panel to trace backend failures. For a timeout on a financial write, check the current document and posted entries before retrying with the same key and input.

## Contract limits

The backend lacks an audit query, organization discovery before authentication, arbitrary role editing, user profile edits, user activation and password reset operations. User administration supports the existing create, lookup, role assignment and membership removal operations. The ledger contract supplies period balances and movements, with no running balance per row or sort option. Payment filters support invoice, dates and status. Invoice filters support invoice dates and status, with no server-side due-date filter. Detailed ledger and party statements use pagination, and printable PDF is produced by the browser. The account hierarchy view shows up to 200 accounts, and the searchable page list supports larger charts. Record selectors page the eligible list through server-side search where the contract supports it. Direct invoice and payment reports are scoped to the signed-in organization.

See [SOAP surface and UI mappings](SOAP-Mapping.md).
