/** Mirrors ERP.Modules.Sales.Application.CustomerPrices.Dtos (backend is the source of truth). */
export type CustomerPricingType = 'FixedPrice' | 'DiscountPercentage'

export interface CustomerPriceDto {
  id: string
  customerId: string
  productId: string
  currencyId: string
  pricingType: CustomerPricingType
  unitPrice: number | null
  discountPercentage: number | null
  minQuantity: number
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
  status: string
  ruleDefinitionId: string | null
  createdAt: string
}

export interface CreateCustomerPriceRequest {
  customerId: string
  productId: string
  currencyId: string
  pricingType: CustomerPricingType
  unitPrice: number | null
  discountPercentage: number | null
  minQuantity: number
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
}

export interface UpdateCustomerPriceRequest {
  pricingType: CustomerPricingType
  unitPrice: number | null
  discountPercentage: number | null
  minQuantity: number
  effectiveFrom: string
  effectiveTo: string | null
  priority: number
}
