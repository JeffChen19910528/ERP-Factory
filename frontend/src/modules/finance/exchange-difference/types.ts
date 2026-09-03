/** Mirrors ERP.Modules.Finance.Application.ExchangeDifference.Dtos, ERP.Modules.Finance.Api.Contracts
 * (ExchangeDifferenceRequests.cs) and ERP.Modules.Finance.Domain.ExchangeDifference enums (backend is the
 * source of truth). docs/specifications/usecases/finance/ExchangeDifferenceManagement.md.
 *
 * Exchange Difference never posts directly - it is a previewable, approvable, postable, reversible document
 * (RevaluationRun) that recognizes exchange gain/loss exclusively through the existing Voucher pipeline. This
 * module displays only what the backend computes; no rate math, no rounding, no gain/loss classification is
 * ever performed client-side. */

export type ExchangeDifferenceType = 'Unrealized' | 'Realized'

export const EXCHANGE_DIFFERENCE_TYPES: ExchangeDifferenceType[] = ['Unrealized', 'Realized']

export type RevaluationScopeType = 'AllForeignCurrencyAccounts' | 'Currency' | 'ExplicitAccounts' | 'ExplicitSettlements'

export const REVALUATION_SCOPE_TYPES: RevaluationScopeType[] = [
  'AllForeignCurrencyAccounts',
  'Currency',
  'ExplicitAccounts',
  'ExplicitSettlements'
]

/** Draft (Preview persisted) -> PendingApproval -> Posted/Rejected; Posted -> Reversed. */
export type RevaluationRunStatus = 'Draft' | 'PendingApproval' | 'Posted' | 'Rejected' | 'Reversed'

export const REVALUATION_RUN_STATUSES: RevaluationRunStatus[] = ['Draft', 'PendingApproval', 'Posted', 'Rejected', 'Reversed']

/** Eligible -> Posted / Skipped (SkipReason) / Failed (FailureReason). */
export type RevaluationResultOutcome = 'Eligible' | 'Posted' | 'Skipped' | 'Failed'

export type ExchangeDifferenceOutcome = 'None' | 'Gain' | 'Loss'

export type SettlementSourceType = 'CashTransaction' | 'BankTransaction'

export const SETTLEMENT_SOURCE_TYPES: SettlementSourceType[] = ['CashTransaction', 'BankTransaction']

/** One persisted RevaluationResult row - every rate and every converted amount is returned, so the posting
 * stays self-explanatory in the UI without a second rate lookup. */
export interface RevaluationResultDto {
  id: string
  accountId: string
  currencyId: string
  fiscalPeriodId: string
  accountGroup: string
  foreignCurrencyAmount: number
  previousRate: number
  revaluationRate: number
  carryingFunctionalAmount: number
  revaluedFunctionalAmount: number
  exchangeDifferenceAmount: number
  differenceOutcome: ExchangeDifferenceOutcome
  outcome: RevaluationResultOutcome
  skipReason?: string | null
  failureReason?: string | null
  settlementSourceType?: SettlementSourceType | null
  settlementReferenceId?: string | null
  voucherId?: string | null
}

export interface RevaluationRunDto {
  id: string
  runNumber: string
  differenceType: ExchangeDifferenceType
  fiscalPeriodId: string
  revaluationDate: string
  scopeType: RevaluationScopeType
  scopeCurrencyId?: string | null
  scopeAccountIds: string[]
  exchangeGainAccountId: string
  exchangeLossAccountId: string
  status: RevaluationRunStatus
  workflowInstanceId?: string | null
  voucherId?: string | null
  reversalVoucherId?: string | null
  reversalReason?: string | null
  rejectionReason?: string | null
  totalExchangeGain: number
  totalExchangeLoss: number
  results: RevaluationResultDto[]
}

/** A single Preview line - computed but never persisted, so it deliberately carries no Id (mirrors
 * DepreciationRunPreviewLineDto's own separation from DepreciationRunLineDto). */
export interface RevaluationPreviewLineDto {
  accountId: string
  accountCode: string
  accountName: string
  accountGroup: string
  currencyId: string
  fiscalPeriodId: string
  foreignCurrencyAmount: number
  previousRate: number
  revaluationRate: number
  carryingFunctionalAmount: number
  revaluedFunctionalAmount: number
  exchangeDifferenceAmount: number
  differenceOutcome: ExchangeDifferenceOutcome
  outcome: RevaluationResultOutcome
  skipReason?: string | null
  failureReason?: string | null
  settlementSourceType?: SettlementSourceType | null
  settlementReferenceId?: string | null
}

export interface RevaluationPreviewDto {
  differenceType: ExchangeDifferenceType
  fiscalPeriodId: string
  revaluationDate: string
  scopeType: RevaluationScopeType
  scopeCurrencyId?: string | null
  scopeAccountIds: string[]
  lines: RevaluationPreviewLineDto[]
  eligibleCount: number
  skippedCount: number
  totalExchangeGain: number
  totalExchangeLoss: number
}

/** One foreign-currency-denominated Account's current exposure at a requested rate date - built from the
 * same preview computation the Revaluation Preview uses, so the two views can never disagree. */
export interface ForeignCurrencyBalanceDto {
  accountId: string
  accountCode: string
  accountName: string
  accountGroup: string
  currencyId: string
  fiscalPeriodId: string
  foreignCurrencyAmount: number
  previousRate: number
  rateAsOfDate: number
  carryingFunctionalAmount: number
  revaluedFunctionalAmount: number
  unrealizedExchangeDifference: number
  differenceOutcome: ExchangeDifferenceOutcome
  alreadyRevaluedForPeriod: boolean
  unavailableReason?: string | null
}

/** Grouped exposure per currency across every foreign-currency Account in scope. */
export interface CurrencyExposureDto {
  currencyId: string
  accountCount: number
  totalForeignCurrencyAmount: number
  totalCarryingFunctionalAmount: number
  totalRevaluedFunctionalAmount: number
  totalUnrealizedExchangeDifference: number
}

export interface ForeignCurrencyBalanceReportDto {
  fiscalPeriodId: string
  asOfDate: string
  balances: ForeignCurrencyBalanceDto[]
  exposureByCurrency: CurrencyExposureDto[]
}

/** Realized/unrealized exchange gain and loss totals for one Fiscal Period, computed from Posted,
 * not-Reversed RevaluationResult rows only. */
export interface ExchangeGainLossByCurrencyDto {
  currencyId: string
  realizedGain: number
  realizedLoss: number
  unrealizedGain: number
  unrealizedLoss: number
  netExchangeDifference: number
}

export interface ExchangeGainLossDto {
  fiscalPeriodId: string
  realizedGain: number
  realizedLoss: number
  unrealizedGain: number
  unrealizedLoss: number
  netExchangeDifference: number
  byCurrency: ExchangeGainLossByCurrencyDto[]
}

/** Per-Account revaluation status inside one Fiscal Period - which foreign-currency Accounts have already
 * been revalued and which are still outstanding. */
export interface RevaluationStatusLineDto {
  accountId: string
  accountCode: string
  accountName: string
  currencyId: string
  isRevalued: boolean
  revaluationRunId?: string | null
  runNumber?: string | null
  exchangeDifferenceAmount?: number | null
  voucherId?: string | null
}

export interface RevaluationStatusDto {
  fiscalPeriodId: string
  totalForeignCurrencyAccounts: number
  revaluedAccounts: number
  outstandingAccounts: number
  lines: RevaluationStatusLineDto[]
}

/** One settlement a Realized Run should recognize exchange difference for. The caller supplies the
 * booking-rate date because this platform's AP/AR invoices carry no currency and no booking rate. */
export interface RevaluationSettlementItemRequest {
  settlementSourceType: SettlementSourceType
  settlementReferenceId: string
  bookingRateDate: string
}

export interface PreviewRevaluationRunRequest {
  differenceType: ExchangeDifferenceType
  fiscalPeriodId: string
  revaluationDate: string
  scopeType: RevaluationScopeType
  scopeCurrencyId?: string | null
  scopeAccountIds?: string[] | null
  settlements?: RevaluationSettlementItemRequest[] | null
}

export interface CreateRevaluationRunRequest extends PreviewRevaluationRunRequest {
  exchangeGainAccountId: string
  exchangeLossAccountId: string
}

export interface ReverseRevaluationRunRequest {
  reversalReason: string
  reversalPostingDate: string
}
