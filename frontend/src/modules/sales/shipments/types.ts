/** Mirrors ERP.Modules.Sales.Application.Shipments.Dtos (backend is the source of truth). */
export interface ShipmentLineInput {
  salesOrderLineId: string
  productId: string
  quantity: number
}

export interface ShipmentLineDto {
  id: string
  salesOrderLineId: string
  productId: string
  quantity: number
}

export interface ShipmentHistoryEntryDto {
  id: string
  action: string
  operatorId: string
  warehouseId: string
  carrierName?: string | null
  trackingNumber?: string | null
  status: string
  reason?: string | null
  occurredAt: string
}

export interface ShipmentDto {
  id: string
  code: string
  salesOrderId: string
  warehouseId: string
  status: string
  carrierName?: string | null
  carrierService?: string | null
  trackingNumber?: string | null
  shippingCost?: number | null
  shipDate?: string | null
  estimatedDeliveryDate?: string | null
  actualDeliveryDate?: string | null
  deliveryNote?: string | null
  remark?: string | null
  lines: ShipmentLineDto[]
  history: ShipmentHistoryEntryDto[]
}

export interface CreateShipmentRequest {
  code: string
  salesOrderId: string
  warehouseId: string
  remark?: string | null
  lines: ShipmentLineInput[]
}

export interface ShipOrderRequest {
  carrierName: string
  carrierService?: string | null
  trackingNumber: string
  shippingCost?: number | null
  shipDate: string
  estimatedDeliveryDate?: string | null
}

export interface ConfirmDeliveryRequest {
  actualDeliveryDate: string
  deliveryNote?: string | null
}

export interface ShipmentDashboardDto {
  pendingShipmentCount: number
  pickingTaskCount: number
  packingTaskCount: number
  todaysShipmentCount: number
  delayedShipmentCount: number
  deliveredOrderCount: number
}
