/** Mirrors ERP.Modules.Sales.Application.CommissionPlans.Dtos (backend is the source of truth). */

export interface CommissionRateTierDto {
  fromAmount: number
  toAmount: number | null
  ratePercentage: number
}

export interface CommissionPlanDto {
  id: string
  code: string
  name: string
  salespersonId: string | null
  salespersonCategory: string | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  tiers: CommissionRateTierDto[]
  status: string
  version: number
  previousVersionId: string | null
  ruleDefinitionId: string | null
  createdAt: string
}

export interface CreateCommissionPlanRequest {
  code: string
  name: string
  salespersonId: string | null
  salespersonCategory: string | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  tiers: CommissionRateTierDto[]
}

export interface UpdateCommissionPlanRequest {
  name: string
  salespersonId: string | null
  salespersonCategory: string | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  tiers: CommissionRateTierDto[]
}
