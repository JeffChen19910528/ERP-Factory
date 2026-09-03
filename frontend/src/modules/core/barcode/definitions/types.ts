/** Mirrors ERP.Modules.Barcode.Application.Definitions.Dtos (backend is the source of truth). */
export interface BarcodeDefinitionDto {
  id: string
  entityType: string
  barcodeTemplateId: string
  isDefault: boolean
}

export interface CreateBarcodeDefinitionRequest {
  entityType: string
  barcodeTemplateId: string
  isDefault: boolean
}
