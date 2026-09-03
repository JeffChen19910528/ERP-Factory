/** Mirrors ERP.Modules.Finance.Application.Depreciation.Dtos and ERP.Modules.Finance.Domain.Depreciation
 * enums (backend is the source of truth). docs/specifications/usecases/finance/DepreciationManagement.md. */
export type DepreciationMethod = 'StraightLine' | 'DecliningBalance' | 'DoubleDecliningBalance' | 'UnitsOfProduction'

export const DEPRECIATION_METHODS: DepreciationMethod[] = [
  'StraightLine',
  'DecliningBalance',
  'DoubleDecliningBalance',
  'UnitsOfProduction'
]

export type DepreciationFrequency = 'Monthly' | 'Quarterly' | 'Annually'

export const DEPRECIATION_FREQUENCIES: DepreciationFrequency[] = ['Monthly', 'Quarterly', 'Annually']

/** Active -> FullyDepreciated (terminal) / Suspended (reversible) / Superseded (terminal, via Reversal). */
export type DepreciationScheduleStatus = 'Active' | 'FullyDepreciated' | 'Superseded' | 'Suspended'

export const DEPRECIATION_SCHEDULE_STATUSES: DepreciationScheduleStatus[] = [
  'Active',
  'FullyDepreciated',
  'Superseded',
  'Suspended'
]

/** Scheduled -> Posted -> Reversed; Posted -> Adjusted when the row is an Adjustment-created period. */
export type DepreciationSchedulePeriodStatus = 'Scheduled' | 'Posted' | 'Reversed' | 'Adjusted'

/** Draft (Preview) -> PendingApproval -> Posted/Rejected; Posted -> Reversed. */
export type DepreciationRunStatus = 'Draft' | 'PendingApproval' | 'Posted' | 'Rejected' | 'Reversed'

export const DEPRECIATION_RUN_STATUSES: DepreciationRunStatus[] = ['Draft', 'PendingApproval', 'Posted', 'Rejected', 'Reversed']

/** Eligible -> Posted / Skipped (SkipReason) / Failed (FailureReason). */
export type DepreciationRunLineOutcome = 'Eligible' | 'Posted' | 'Skipped' | 'Failed'

/** The three mutually exclusive DepreciationRun.Scope modes. */
export type DepreciationRunScopeType = 'AllEligibleAssets' | 'AssetCategory' | 'ExplicitAssets'

export const DEPRECIATION_RUN_SCOPE_TYPES: DepreciationRunScopeType[] = ['AllEligibleAssets', 'AssetCategory', 'ExplicitAssets']

export interface DepreciationSchedulePeriodDto {
  id: string
  periodNumber: number
  fiscalPeriodId: string
  periodStartDate: string
  periodEndDate?: string | null
  depreciationAmount: number
  accumulatedDepreciationAsOf: number
  netBookValueAsOf: number
  actualUnitsProduced?: number | null
  status: DepreciationSchedulePeriodStatus
  depreciationRunId?: string | null
  voucherId?: string | null
  isAdjustment: boolean
  adjustmentReason?: string | null
}

export interface DepreciationScheduleDto {
  id: string
  fixedAssetId: string
  assetCategoryId: string
  method: DepreciationMethod
  depreciableBase: number
  residualValue: number
  usefulLifeMonths?: number | null
  depreciationRate?: number | null
  totalProductionUnits?: number | null
  depreciationStartDate: string
  depreciationEndDate?: string | null
  frequency: DepreciationFrequency
  status: DepreciationScheduleStatus
  accumulatedDepreciation: number
  netBookValue: number
  periods: DepreciationSchedulePeriodDto[]
}

/** Every DepreciationSchedulePeriod across every Schedule (including Superseded ones) ever created
 * for one FixedAsset. */
export interface DepreciationHistoryDto {
  fixedAssetId: string
  schedules: DepreciationScheduleDto[]
}

/** Static, read-only reference metadata for one of the four supported DepreciationMethod enum values. */
export interface DepreciationMethodMetadataDto {
  method: DepreciationMethod
  displayName: string
  requiresUsefulLifeMonths: boolean
  requiresDepreciationRate: boolean
  requiresTotalProductionUnits: boolean
  description: string
}

export interface DepreciationRunLineDto {
  id: string
  fixedAssetId: string
  depreciationScheduleId: string
  depreciationSchedulePeriodId?: string | null
  depreciationAmount: number
  outcome: DepreciationRunLineOutcome
  skipReason?: string | null
  failureReason?: string | null
  voucherId?: string | null
}

export interface DepreciationRunDto {
  id: string
  runNumber: string
  fiscalPeriodId: string
  runDate: string
  scopeType: DepreciationRunScopeType
  scopeAssetCategoryId?: string | null
  scopeAssetIds: string[]
  status: DepreciationRunStatus
  workflowInstanceId?: string | null
  rejectionReason?: string | null
  lines: DepreciationRunLineDto[]
}

/** A single Preview line, computed but never persisted - separate from DepreciationRunLineDto so Preview
 * never implies a stored Id. */
export interface DepreciationRunPreviewLineDto {
  fixedAssetId: string
  depreciationScheduleId: string
  depreciationSchedulePeriodId?: string | null
  depreciationAmount: number
  outcome: DepreciationRunLineOutcome
  skipReason?: string | null
  failureReason?: string | null
}

export interface DepreciationRunPreviewDto {
  fiscalPeriodId: string
  runDate: string
  scopeType: DepreciationRunScopeType
  scopeAssetCategoryId?: string | null
  scopeAssetIds: string[]
  lines: DepreciationRunPreviewLineDto[]
}

export interface CreateDepreciationScheduleRequest {
  fixedAssetId: string
  method: DepreciationMethod
  residualValue: number
  usefulLifeMonths?: number | null
  depreciationRate?: number | null
  totalProductionUnits?: number | null
  depreciationStartDate: string
  frequency: DepreciationFrequency
}

export interface CreateDepreciationAdjustmentRequest {
  amount: number
  reason: string
  periodDate: string
}

export interface ReverseDepreciationPeriodRequest {
  depreciationScheduleId: string
  reversalPostingDate: string
}

export interface PreviewDepreciationRunRequest {
  fiscalPeriodId: string
  runDate: string
  scopeType: DepreciationRunScopeType
  scopeAssetCategoryId?: string | null
  scopeAssetIds?: string[] | null
  actualUnitsProducedByAssetId?: Record<string, number> | null
}

export interface CreateDepreciationRunRequest {
  fiscalPeriodId: string
  runDate: string
  scopeType: DepreciationRunScopeType
  scopeAssetCategoryId?: string | null
  scopeAssetIds?: string[] | null
  actualUnitsProducedByAssetId?: Record<string, number> | null
}
