/** Mirrors ERP.Modules.Finance.Application.Closing.Dtos and ERP.Modules.Finance.Domain.Closing enums
 * (backend is the source of truth). docs/specifications/usecases/finance/FinancialClosing.md.
 *
 * Financial Closing is a control/orchestration capability, never a second accounting engine - it never
 * creates a Journal Entry, never touches LedgerBalance. The UI here is a decision-support surface only;
 * every restriction (unresolved exceptions, wrong FiscalPeriod/FiscalYear status, an already-pending
 * attempt, company isolation) is re-enforced server-side regardless of what this UI shows or allows. */

/** PeriodClose/PeriodReopen are used only by PeriodClosing; YearClose/YearReopen only by YearEndClosing. */
export type ClosingType = 'PeriodClose' | 'PeriodReopen' | 'YearClose' | 'YearReopen'

export const PERIOD_CLOSING_TYPES: ClosingType[] = ['PeriodClose', 'PeriodReopen']
export const YEAR_END_CLOSING_TYPES: ClosingType[] = ['YearClose', 'YearReopen']

/** Draft (readiness computed, not yet submitted) -> PendingApproval -> Approved/Rejected;
 * Approved -> Executed. Executed and Rejected are both terminal for that specific attempt row - a new
 * attempt is always a new row (Business Rule 3). */
export type ClosingStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Executed'

export const CLOSING_STATUSES: ClosingStatus[] = ['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Executed']

/** A fixed, documented set - not an invented rule engine. ExchangeDifferencePosted/TaxPostingComplete/
 * RequiredAdjustmentsPosted always resolve to NotApplicable this sprint (those capabilities do not exist
 * yet). */
export type ClosingChecklistItemType =
  | 'NoDraftJournalEntries'
  | 'NoDraftOrPendingVouchers'
  | 'NoPendingSupplierInvoices'
  | 'NoPendingCustomerInvoices'
  | 'CashPeriodClosingComplete'
  | 'BankPeriodClosingComplete'
  | 'NoPendingDepreciationRuns'
  | 'NoPendingFixedAssetTransactions'
  | 'ExchangeDifferencePosted'
  | 'TaxPostingComplete'
  | 'RequiredAdjustmentsPosted'

/** Passed/Failed/NotApplicable - a feature not yet built is NotApplicable, never silently Passed. */
export type ClosingChecklistResult = 'Passed' | 'Failed' | 'NotApplicable'

export interface ClosingChecklistItemDto {
  id: string
  itemType: ClosingChecklistItemType
  result: ClosingChecklistResult
  detail: string
  overrideJustification?: string | null
}

export interface PeriodClosingDto {
  id: string
  fiscalPeriodId: string
  fiscalYearId: string
  closingType: ClosingType
  status: ClosingStatus
  reason: string
  workflowInstanceId?: string | null
  rejectionReason?: string | null
  hasExceptions: boolean
  checklist: ClosingChecklistItemDto[]
  createdAt: string
  createdBy: string
  updatedAt?: string | null
  updatedBy?: string | null
}

export interface YearEndClosingDto {
  id: string
  fiscalYearId: string
  closingType: ClosingType
  status: ClosingStatus
  reason: string
  workflowInstanceId?: string | null
  rejectionReason?: string | null
  createdAt: string
  createdBy: string
  updatedAt?: string | null
  updatedBy?: string | null
}

/** A read-only preview line, computed but never persisted - RunClosingReadinessQuery's own result shape,
 * distinct from ClosingChecklistItemDto (no Id, no OverrideJustification - an override only ever means
 * something on a persisted Draft's own checklist row, not a live preview). */
export interface ClosingReadinessItemDto {
  itemType: ClosingChecklistItemType
  result: ClosingChecklistResult
  detail: string
}

export interface ClosingReadinessDto {
  fiscalPeriodId: string
  checklist: ClosingReadinessItemDto[]
}

/** Year-End Closing's own single derived check - every FiscalPeriod in the Year must have reached Closed
 * via an Executed PeriodClose PeriodClosing row. Not a repeat of the Period checklist table. */
export interface YearEndClosingReadinessDto {
  fiscalYearId: string
  everyPeriodClosed: boolean
  everyPeriodHasExecutedPeriodClose: boolean
  isReady: boolean
}

export interface CreatePeriodClosingRequest {
  fiscalPeriodId: string
  closingType: ClosingType
  reason: string
}

export interface ChecklistOverrideRequest {
  checklistItemId: string
  overrideJustification: string
}

export interface SubmitPeriodClosingRequest {
  overrides?: ChecklistOverrideRequest[] | null
}

export interface CreateYearEndClosingRequest {
  fiscalYearId: string
  closingType: ClosingType
  reason: string
}
