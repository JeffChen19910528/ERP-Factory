/** Mirrors ERP.Modules.Sales.Application.Promotions.Dtos (backend is the source of truth). */
export type PromotionType = 'Percentage' | 'FixedAmount' | 'BuyXGetY'

export interface PromotionDto {
  id: string
  code: string
  name: string
  promotionType: PromotionType
  discountValue: number | null
  buyQuantity: number | null
  getQuantity: number | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  customerIds: string[]
  customerCategory: string | null
  productIds: string[]
  productCategory: string | null
  status: string
  version: number
  previousVersionId: string | null
  ruleDefinitionId: string | null
  createdAt: string
}

export interface CreatePromotionRequest {
  code: string
  name: string
  promotionType: PromotionType
  discountValue: number | null
  buyQuantity: number | null
  getQuantity: number | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  customerIds: string[] | null
  customerCategory: string | null
  productIds: string[] | null
  productCategory: string | null
}

export interface UpdatePromotionRequest {
  name: string
  promotionType: PromotionType
  discountValue: number | null
  buyQuantity: number | null
  getQuantity: number | null
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  customerIds: string[] | null
  customerCategory: string | null
  productIds: string[] | null
  productCategory: string | null
}
