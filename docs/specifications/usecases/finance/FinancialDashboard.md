# Financial Dashboard

## Business Summary

Financial Dashboard gives management a consolidated, at-a-glance view of Finance's own already-posted state -
Cash & Bank position, Accounts Receivable/Payable outstanding, Revenue/Expense, Budget vs Actual, Fixed Asset
position, Exchange Gain/Loss, Tax position, current Fiscal Period/Closing status, and recent posting activity.

It is a **read/analytics feature only**. It is never a second source of truth for General Ledger, Voucher,
Journal, Accounts Payable, Accounts Receivable, Cash, Bank, Budget, Fixed Asset, Depreciation, Financial
Closing, Exchange Difference, or Tax Posting - every number rendered is either an already-authoritative
existing Finance query result, or a pure aggregation (sum/count) over already-posted data reached through an
existing repository. Financial Dashboard creates no accounting entries, mutates no balance, and never bypasses
Voucher/Journal/General Ledger.

## What Already Exists — Verified, Not Rebuilt

- **Dashboard Framework** (`src/Modules/Core/Dashboard`, Phase 3.2): `DashboardDefinition`/`DashboardWidget`
  (KpiCard/Chart/Table, grid position, drill-down data), `GetDashboardDataQuery` runtime evaluation resolving
  each widget's provider and shaping the result. Reused verbatim - not modified.
- **Reporting Engine** (`src/Modules/Core/Reporting`, Phase 3.2): `IReportDataProvider`/
  `IReportDataProviderRegistry`, the plugin seam any module registers its own provider against from its own
  `AddXModule` DI extension. Reused verbatim - not modified.
- **Every KPI's underlying Finance data source** - see "Data Sources" below. None of these were altered by
  this feature.

## Objectives

- Render Cash/Bank position, AR/AP outstanding, Revenue/Expense, Budget vs Actual, Fixed Asset position,
  Exchange Gain/Loss, Tax position, Fiscal Period/Closing status, and Recent Activity for the current
  Company, sourced exclusively from already-authoritative Finance data.
- Enforce Company isolation and defense-in-depth permission checks on every widget, independent of the
  dashboard-level access gate.
- Never recalculate accounting logic; never create a duplicate GL/AP/AR/Tax/Budget/Depreciation/
  Exchange-Difference calculation engine.

## Data Sources (Provider → Authoritative Query)

| ProviderKey | Underlying query (unchanged) | New? |
|---|---|---|
| `Finance.CashBalance` | `GetCashBalanceSummaryQuery` → per-account `GetCashBalanceQuery` | Rollup only |
| `Finance.BankBalance` | `GetBankBalanceSummaryQuery` → per-account `GetBankBalanceQuery` | Rollup only |
| `Finance.AccountsReceivableAging` | `GetAccountsReceivableAgingQuery` | No |
| `Finance.AccountsPayableAging` | `GetAccountsPayableAgingQuery` | No |
| `Finance.IncomeStatementSummary` | `GetIncomeStatementSummaryQuery` (new, modeled on `GetTrialBalanceQuery`) | Yes |
| `Finance.BudgetVsActual` | `GetBudgetRollupQuery` → per-definition `GetBudgetVsActualQuery` | Rollup only |
| `Finance.FixedAssetSummary` | `GetFixedAssetSummaryQuery` → per-asset `IAccumulatedDepreciationQuery` | Rollup only |
| `Finance.ExchangeGainLoss` | `GetExchangeGainLossQuery` | No |
| `Finance.TaxPosition` | `GetTaxPositionSummaryQuery` → per-profile `GetTaxSettlementStatusQuery` | Rollup only |
| `Finance.ClosingStatus` | `GetCurrentFiscalPeriodStatusQuery` | Yes (thin) |
| `Finance.RecentActivity` | `SearchVouchersQuery` | No |

Only `GetIncomeStatementSummaryQuery` is a genuinely new authoritative Finance capability (Revenue/Expense,
absent from the platform before this sprint). Every other addition is aggregation/composition over an
existing, unmodified query.

## Security Model

- **Company isolation**: every provider resolves scope from `ICurrentUserContext.RequireCompanyId()`. The
  Dashboard/Reporting framework's `GetDataAsync(Guid tenantId, ...)` parameter is a distinct, broader Tenant
  concept and is never used for Finance scoping; no provider accepts CompanyId as a client-suppliable
  parameter.
- **Defense-in-depth permissions**: Finance query handlers enforce permissions only at the API controller
  `[Authorize]` layer historically. Since providers dispatch queries directly via MediatR, bypassing
  controllers, each provider independently checks its own correct underlying Finance read permission and
  throws `UnauthorizedAccessException` on failure, before the dashboard-level `Finance.Dashboard.Read` gate
  is ever the only thing standing between a user and the data.
- **Read-only**: no provider or new query reaches any Command/mutation path - verified by code review and a
  dedicated security review with no Critical/High findings.

## Frontend

`frontend/src/modules/finance/dashboard/FinancialDashboardView.vue` - a thin consumer of the framework's own
`DashboardRenderer.vue`. One-time setup (Create + AddWidget×11 + Activate, permission-gated) uses the
framework's own existing admin commands; no new backend seeding infrastructure exists or was introduced.
Per-widget drill-down into Finance detail screens is presentation-only (a static route map), since the
framework's `DrillDownTargetType` supports only Report/Dashboard targets.

## Known, Accepted Limitations

- **Multi-currency**: no formal reporting/base-currency concept exists anywhere in this platform yet (Budget
  vs Actual is itself documented as single-currency). Rollup queries sum native amounts; no currency
  conversion was invented to work around this pre-existing platform gap.
- **Request-time period filtering**: `GetDashboardDataQuery` takes no per-request parameters - period changes
  are applied via `UpdateDashboardWidgetCommand` against the widget's stored `fiscalPeriodId`, not a live
  filter control.
- **Closing readiness checklist**: `Finance.ClosingStatus` returns Fiscal Period identity/status only, not the
  full `ClosingReadinessService` checklist (disproportionate to a status widget).
- **Frontend test coverage**: this repository has no frontend unit/component test infrastructure anywhere
  (pre-existing, repo-wide gap, not introduced or resolved by this feature).

See `src/Modules/Finance/README.md`'s "Financial Dashboard" section and `CHANGELOG.md`'s "Phase 7 — Finance:
Financial Dashboard" entry for the full implementation write-up, including test counts and build/security
review results.
