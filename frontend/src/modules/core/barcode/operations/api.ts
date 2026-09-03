import { http, type ApiResponse } from '../../../../api/http'
import type {
  BarcodeValidationResultDto,
  GenerateBarcodeRequest,
  GeneratedBarcodeDto,
  ParseBarcodeRequest,
  ParsedBarcodeDto,
  ValidateBarcodeRequest
} from './types'

export const barcodeOperationsApi = {
  async generate(request: GenerateBarcodeRequest): Promise<GeneratedBarcodeDto> {
    const response = await http.post<ApiResponse<GeneratedBarcodeDto>>('/api/v1/barcode/generate', request)
    return response.data.data
  },

  async parse(request: ParseBarcodeRequest): Promise<ParsedBarcodeDto> {
    const response = await http.post<ApiResponse<ParsedBarcodeDto>>('/api/v1/barcode/parse', request)
    return response.data.data
  },

  async validate(request: ValidateBarcodeRequest): Promise<BarcodeValidationResultDto> {
    const response = await http.post<ApiResponse<BarcodeValidationResultDto>>('/api/v1/barcode/validate', request)
    return response.data.data
  }
}
