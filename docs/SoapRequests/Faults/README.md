# SOAP fault examples

| Request | Preconditions | Fault code |
|---|---|---|
| [AnonymousAccountRead](AnonymousAccountRead.http) | Send as given | `UNAUTHENTICATED` |
| [InvalidLogin](InvalidLogin.http) | Set `invalidPassword` to any nonempty value | `UNAUTHENTICATED` |
| [ForbiddenCreateAccount](ForbiddenCreateAccount.http) | Log in as Viewer | `FORBIDDEN` |
| [ClosedPeriodPosting](ClosedPeriodPosting.http) | Use an approved voucher inside a closed or uncovered period and an authorized approver | `ACCOUNTING_PERIOD_CLOSED` |

Each request has an adjacent SOAP XML response showing the typed fault. Clients should branch on `ErrorCode` and keep `CorrelationId` with diagnostic records.
