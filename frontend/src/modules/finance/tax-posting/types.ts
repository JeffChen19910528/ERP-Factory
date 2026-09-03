/** Mirrors ERP.Modules.Finance.Application.TaxPosting.Dtos, ERP.Modules.Finance.Api.Contracts
 * (TaxPostingRequests.cs) and ERP.Modules.Finance.Domain.TaxPosting enums (backend is the source of truth).
 * docs/specifications/usecases/finance/TaxPosting.md.
 *
 * Tax Posting never posts directly to General Ledger - every posting goes through the existing
 * Voucher/Journal pipeline. This module displays only what the backend computes; no rate math, no rounding is
 * ever performed client-side. "Tax Period" is not a separate concept here - it is always the same FiscalPeriod
 * Financial Closing already manages. */

export type TaxDirection = 'Input' | 'Output'

export const TAX_DIRECTIONS: TaxDirection[] = ['Input', 'Output']

export type TaxPostingStatus = 'Draft' | 'Posted' | 'Skipped' | 'Reversed'

export const TAX_POSTING_STATUSES: TaxPostingStatus[] = ['Draft', 'Posted', 'Skipped', 'Reversed']

export type TaxSettlementStatus = 'Draft' | 'Settled' | 'Reversed'

export const TAX_SETTLEMENT_STATUSES: TaxSettlementStatus[] = ['Draft', 'Settled', 'Reversed']

export interface TaxAccountMappingDto {
  id: string
  companyId: string
  taxProfileId: string
  direction: TaxDirection
  accountId: string
  isActive: boolean
  createdAt: string
}

export interface CreateTaxAccountMappingRequest {
  taxProfileId: string
  direction: TaxDirection
  accountId: string
}

export interface UpdateTaxAccountMappingRequest {
  accountId: string
}

export interface PreviewTaxPostingRequest {
  direction: TaxDirection
  sourceReferenceType: string
  sourceReferenceId: string
  taxProfileId?: string | null
  taxableAmount: number
  currencyId?: string | null
  fiscalPeriodId: string
  postingDate: string
}

export interface TaxPostingPreviewDto {
  isExempt: boolean
  exemptReason: string | null
  taxProfileId: string | null
  taxRate: number
  taxableAmount: number
  taxAmount: number
  taxAccountId: string | null
  expectedIdempotencyKey: string
  alreadyPosted: boolean
}

export interface PostTaxPostingRequest {
  direction: TaxDirection
  sourceReferenceType: string
  sourceReferenceId: string
  taxProfileId?: string | null
  taxableAmount: number
  contraAccountId: string
  currencyId?: string | null
  fiscalPeriodId: string
  postingDate: string
  description?: string | null
}

export interface AdjustTaxPostingRequest {
  adjustmentSourceReferenceId: string
  adjustmentTaxAmount: number
  contraAccountId: string
  fiscalPeriodId: string
  postingDate: string
  reason: string
}

export interface ReverseTaxPostingRequest {
  reversalReason: string
  reversalPostingDate: string
}

export interface TaxPostingDto {
  id: string
  companyId: string
  postingNumber: string
  direction: TaxDirection
  sourceReferenceType: string
  sourceReferenceId: string
  taxProfileId: string | null
  taxRate: number
  taxableAmount: number
  taxAmount: number
  currencyId: string | null
  fiscalPeriodId: string
  postingDate: string
  taxAccountId: string
  status: TaxPostingStatus
  voucherId: string | null
  reversalVoucherId: string | null
  reversalReason: string | null
  skipReason: string | null
  adjustmentOfTaxPostingId: string | null
  adjustmentReason: string | null
  taxSettlementId: string | null
  description: string | null
  createdAt: string
}

export interface TaxPeriodStatusDto {
  fiscalPeriodId: string
  periodStatus: string
  isOpen: boolean
}

export interface CreateTaxSettlementRequest {
  fiscalPeriodId: string
  taxProfileId: string
  settlementDate: string
  clearingAccountId: string
}

export interface ReverseTaxSettlementRequest {
  reversalReason: string
  reversalPostingDate: string
}

export interface TaxSettlementPreviewDto {
  fiscalPeriodId: string
  taxProfileId: string
  totalInputTax: number
  totalOutputTax: number
  netAmount: number
  eligibleTaxPostingIds: string[]
}

export interface TaxSettlementDto {
  id: string
  companyId: string
  settlementNumber: string
  fiscalPeriodId: string
  taxProfileId: string
  settlementDate: string
  totalInputTax: number
  totalOutputTax: number
  netAmount: number
  clearingAccountId: string
  includedTaxPostingIds: string[]
  status: TaxSettlementStatus
  voucherId: string | null
  reversalVoucherId: string | null
  reversalReason: string | null
  createdAt: string
}

export interface TaxSettlementStatusDto {
  hasSettlement: boolean
  taxSettlementId: string | null
  status: TaxSettlementStatus | null
  totalInputTax: number | null
  totalOutputTax: number | null
  netAmount: number | null
}
