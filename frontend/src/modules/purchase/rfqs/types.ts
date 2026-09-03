/** Mirrors ERP.Modules.Purchase.Application.Rfqs.Dtos (backend is the source of truth). */
export interface RfqLineDto {
  id: string
  productId: string
  description?: string | null
  quantity: number
  warehouseId: string
}

export interface RfqSupplierDto {
  id: string
  supplierId: string
  invitedAt: string
}

export interface RfqDto {
  id: string
  code: string
  previousRfqId?: string | null
  expirationDate: string
  remark?: string | null
  status: string
  sourcePurchaseRequestIds: string[]
  lines: RfqLineDto[]
  suppliers: RfqSupplierDto[]
}

export interface CreateRfqRequest {
  purchaseRequestIds: string[]
  expirationDate: string
  remark?: string | null
}

export interface ReviseRfqRequest {
  newExpirationDate: string
}
