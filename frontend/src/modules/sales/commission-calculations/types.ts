/** Mirrors ERP.Modules.Sales.Application.CommissionCalculations.Dtos (backend is the source of truth). */

export interface CommissionCalculationDto {
  id: string
  salesOrderId: string
  salespersonId: string
  commissionPlanId: string
  orderTotal: number
  computedAmount: number
  status: string
  rejectionReason: string | null
  voidReason: string | null
  createdAt: string
}
