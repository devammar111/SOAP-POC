# Accounting concepts for developers

A **debit** and a **credit** are sides of the same transaction. The account type determines which side increases its normal balance.

| Account type | Normal balance | Increases with |
|---|---|---|
| Asset | Debit | Debit |
| Liability | Credit | Credit |
| Equity | Credit | Credit |
| Revenue | Credit | Credit |
| Expense | Debit | Debit |

A **chart of accounts** groups accounts by type. A non-posting parent organizes accounts while active posting accounts accept transaction lines.
 Changing an account type after it has financial references is prohibited because that would change historical report interpretation.

A **voucher** groups journal lines. Submission requires at least two entries and equal positive debits and credits. An approver distinct 
from the creator approves the voucher. Posting checks the accounting period and the accounts again, then appends **general ledger** rows.
 A posted voucher reversal adds equal, opposite entries dated in an open period. An as-of report before that reversal still includes the
 original movement.

An **invoice** establishes a customer receivable or supplier payable when issued. Each line uses quantity times unit price, less line discount.
 The server calculates line tax on the discounted net. It rounds gross and tax to four decimals using half-away-from-zero rounding, 
 then sums the lines. Sales issue debits receivables and credits revenue and output tax. Purchase issue debits expense or inventory and input tax,
 and credits payables. The API stores the settlement account with the invoice so a later mapping change does not redirect payments for existing
 invoices.

Customer payments debit cash or bank and credit receivables. Supplier payments debit payables and credit cash or bank. Net applied payments 
determine the outstanding amount and status. A payment reversal restores outstanding and posts the opposite voucher.
 Cancelling an issued invoice requires reversing all outstanding applied payments first.

The **trial balance** presents each account's debit or credit closing position. Opening equals all prior postings, period debits and credits
 include both range boundaries, and closing is opening plus debits less credits before assigning the debit or credit column.
 Total debit equals total credit. In a single-account balance the sign is normal-side positive. Opening in the trial balance is debit-positive.

The **balance sheet** presents assets, liabilities, equity and unclosed net earnings through an as-of date. Total liabilities and equity includes
 net earnings. This maintains assets equal to liabilities plus equity including earnings. The **profit and loss** report includes only revenue
 and expenses within the requested dates. Closing entries, if used, are normal journal vouchers, and the POC does not schedule them.

**Aging** identifies unsettled invoices as of a specified date and buckets balances by days since due date. **Statements** list invoice issuance,
 payments and dated reversal events with opening and closing balances. These subledger reports cover transactions created in the invoice and 
 payment workflows. Manual journals against control accounts appear in the general ledger and can make those control balances diverge
 from the subledger.

The base currency is PKR. Monetary input uses PostgreSQL `numeric(19,4)`. Rates, discount rules and invoice item posting accounts are
 supplied by the caller. Cash and bank payment accounts and AR, AP and tax mappings belong to the organization. Closed periods prevent
 posting until reopened by an authorized user.

## Development chart of accounts

| Parent | Active posting accounts |
|---|---|
| 1000 Assets | 1010 Cash, 1020 Bank, 1100 Accounts Receivable, 1200 Inventory, 1300 Recoverable Input Tax |
| 2000 Liabilities | 2100 Accounts Payable, 2200 Output Tax Payable |
| 3000 Equity | 3100 Owner Capital |
| 4000 Revenue | 4100 Sales Revenue |
| 5000 Expenses | 5100 Operating Expense |

The parent accounts group the chart. Balance and report lines are calculated from ledger postings on individual accounts. Use the chart
 hierarchy for any desired parent rollups.
