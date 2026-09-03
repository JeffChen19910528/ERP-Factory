/** Mirrors ERP.Modules.Finance.Application.FixedAssets.Dtos (backend is the source of truth). */
export type FixedAssetStatus = 'Draft' | 'Acquired' | 'InService' | 'Disposed' | 'Retired'

export const FIXED_ASSET_STATUSES: FixedAssetStatus[] = ['Draft', 'Acquired', 'InService', 'Disposed', 'Retired']

/** Declared by the caller at SubmitForDisposal time - Retirement is structurally a Disposal with zero
 * proceeds, not a separate posting shape (docs/specifications/usecases/finance/FixedAssetManagement.md). */
export type DisposalKind = 'Sale' | 'Retirement'

export const DISPOSAL_KINDS: DisposalKind[] = ['Sale', 'Retirement']

export interface FixedAssetDto {
  id: string
  assetNumber: string
  assetName: string
  assetCategoryId: string
  acquisitionDate?: string | null
  acquisitionCost: number
  additionalCost: number
  capitalizedCost: number
  capitalizedCostAsPosted?: number | null
  supplierId?: string | null
  supplierInvoiceId?: string | null
  warehouseLocationId?: string | null
  locationDescription?: string | null
  departmentId?: string | null
  custodianName?: string | null
  currencyId?: string | null
  status: FixedAssetStatus
  workflowInstanceId?: string | null
  capitalizationVoucherId?: string | null
  disposalVoucherId?: string | null
  disposalDate?: string | null
  disposalProceeds?: number | null
  disposalReason?: string | null
  retirementDate?: string | null
  retirementReason?: string | null
  remark?: string | null
}

/** Append-only - every physical/organizational relocation of an Asset (docs/specifications/usecases/finance/
 * FixedAssetManagement.md, Domain Model - AssetTransferHistory). */
export interface AssetTransferHistoryDto {
  id: string
  transferDate: string
  fromLocation?: string | null
  toLocation?: string | null
  fromDepartmentId?: string | null
  toDepartmentId?: string | null
  fromCustodianName?: string | null
  toCustodianName?: string | null
  reason?: string | null
  performedByUserId: string
}

/** Append-only - every Revalue of an Asset (docs/specifications/usecases/finance/FixedAssetManagement.md,
 * Domain Model - AssetValuationHistory). */
export interface AssetValuationHistoryDto {
  id: string
  valuationDate: string
  previousValue: number
  newValue: number
  revaluationReason?: string | null
  appraisedBy?: string | null
  performedByUserId: string
}

/** Append-only - every lifecycle Status transition of an Asset (docs/specifications/usecases/finance/
 * FixedAssetManagement.md, Domain Model - AssetStatusHistory). */
export interface AssetStatusHistoryDto {
  id: string
  fromStatus: string
  toStatus: string
  changedAtUtc: string
  changedByUserId: string
  reason?: string | null
}

export interface FixedAssetHistoryDto {
  fixedAssetId: string
  transferHistory: AssetTransferHistoryDto[]
  valuationHistory: AssetValuationHistoryDto[]
  statusHistory: AssetStatusHistoryDto[]
}

export interface CreateFixedAssetRequest {
  assetName: string
  assetCategoryId: string
  warehouseLocationId?: string | null
  locationDescription?: string | null
  departmentId?: string | null
  custodianName?: string | null
  remark?: string | null
}

export interface UpdateFixedAssetRequest {
  assetName: string
  warehouseLocationId?: string | null
  locationDescription?: string | null
  departmentId?: string | null
  custodianName?: string | null
  remark?: string | null
}

export interface AcquireFixedAssetRequest {
  acquisitionDate: string
  acquisitionCost: number
  supplierId?: string | null
  supplierInvoiceId?: string | null
  currencyId: string
}

export interface AddAdditionalCostRequest {
  amount: number
}

export interface SubmitFixedAssetCapitalizationRequest {
  fiscalPeriodId: string
  postingDate: string
  offsetAccountId?: string | null
}

export interface TransferFixedAssetRequest {
  toLocation?: string | null
  toDepartmentId?: string | null
  toCustodianName?: string | null
  reason?: string | null
}

export interface RevalueFixedAssetRequest {
  newValue: number
  reason?: string | null
  appraisedBy?: string | null
}

export interface SubmitFixedAssetDisposalRequest {
  disposalKind: DisposalKind
  disposalProceeds: number
  reason?: string | null
  fiscalPeriodId: string
  postingDate: string
  offsetAccountId?: string | null
  gainLossAccountId: string
}
