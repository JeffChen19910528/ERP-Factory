import type { BarcodeSymbology } from '../templates/types'

export interface GeneratedBarcodeDto {
  rawValue: string
  symbology: string
  displayValue: string
}

export interface ParsedBarcodeDto {
  symbology: string
  fields: Record<string, string>
  isValid: boolean
  errors: string[]
}

export interface BarcodeValidationResultDto {
  isValid: boolean
  errors: string[]
}

export interface GenerateBarcodeRequest {
  entityType?: string | null
  templateId?: string | null
  fieldValues: Record<string, string>
}

export interface ParseBarcodeRequest {
  rawValue: string
  symbology: BarcodeSymbology
}

export interface ValidateBarcodeRequest {
  rawValue: string
  symbology: BarcodeSymbology
}
