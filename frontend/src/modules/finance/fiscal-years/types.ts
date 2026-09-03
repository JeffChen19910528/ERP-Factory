/** Mirrors ERP.Modules.Finance.Application.FiscalYears.Dtos (backend is the source of truth). The terminal
 * `Closed` value and its Reopen path were added by the Financial Closing sprint (docs/specifications/
 * usecases/finance/FinancialClosing.md) - FiscalYear.CompleteYearEndClosing/ReopenYear, orchestrated via
 * modules/finance/closing, are what actually reach/leave it. */
export type FiscalYearStatus = 'Open' | 'PendingClose' | 'Closed'

export type FiscalPeriodStatus = 'Open' | 'Locked' | 'Closed'

export const FISCAL_YEAR_STATUSES: FiscalYearStatus[] = ['Open', 'PendingClose', 'Closed']

export const FISCAL_PERIOD_STATUSES: FiscalPeriodStatus[] = ['Open', 'Locked', 'Closed']

export interface FiscalPeriodDto {
  id: string
  periodNumber: number
  startDate: string
  endDate: string
  status: FiscalPeriodStatus
}

export interface FiscalYearDto {
  id: string
  code: string
  startDate: string
  endDate: string
  status: FiscalYearStatus
  periods: FiscalPeriodDto[]
}

export interface OpenFiscalYearRequest {
  code: string
  startDate: string
  endDate: string
  periodCount: number
}
