/** Mirrors ERP.Modules.Barcode.Application.Templates.Dtos (backend is the source of truth). */
export type BarcodeSymbology = 'Ean13' | 'Code128' | 'QrCode' | 'Gs1'
export type BarcodeTemplateStatus = 'Active' | 'Inactive'

export interface Gs1ElementDefinitionDto {
  id: string
  applicationIdentifier: string
  fieldName: string
  order: number
  isFixedLength: boolean
  fixedLength?: number | null
}

export interface BarcodeTemplateDto {
  id: string
  name: string
  symbology: BarcodeSymbology
  formatPattern?: string | null
  status: BarcodeTemplateStatus
  remark?: string | null
  gs1Elements: Gs1ElementDefinitionDto[]
}

export interface Gs1ElementInput {
  applicationIdentifier: string
  fieldName: string
  order: number
}

export interface CreateBarcodeTemplateRequest {
  name: string
  symbology: BarcodeSymbology
  formatPattern?: string | null
  gs1Elements: Gs1ElementInput[]
  remark?: string | null
}

export const BARCODE_SYMBOLOGIES: BarcodeSymbology[] = ['Ean13', 'Code128', 'QrCode', 'Gs1']

export const GS1_APPLICATION_IDENTIFIERS = ['01', '10', '21', '17', '11', '30', '37']
