/** Mirrors ERP.Modules.Finance.Application.LedgerBalances.Dtos (backend is the source of truth). */
export interface LedgerBalanceDto {
  id: string
  accountId: string
  fiscalPeriodId: string
  openingBalance: number
  periodDebitTotal: number
  periodCreditTotal: number
  closingBalance: number
}

export interface TrialBalanceRowDto {
  accountId: string
  accountCode: string
  accountName: string
  accountGroup: string
  periodDebitTotal: number
  periodCreditTotal: number
  closingBalance: number
}

export interface TrialBalanceDto {
  fiscalPeriodId: string
  rows: TrialBalanceRowDto[]
  totalDebit: number
  totalCredit: number
}

/** Financial Reports sprint (docs/specifications/usecases/finance/FinancialReports.md) - one Asset/
 * Liability/Equity Account's own ClosingBalance as of a Fiscal Period. */
export interface BalanceSheetLineDto {
  accountId: string
  accountCode: string
  accountName: string
  accountGroup: string
  closingBalance: number
}

export interface BalanceSheetDto {
  fiscalPeriodId: string
  assetLines: BalanceSheetLineDto[]
  liabilityLines: BalanceSheetLineDto[]
  equityLines: BalanceSheetLineDto[]
  totalAssets: number
  totalLiabilities: number
  totalEquity: number
}

/** Indirect Method Cash Flow Statement (docs/specifications/usecases/finance/FinancialReports.md). */
export interface CashFlowLineDto {
  accountId: string
  accountCode: string
  accountName: string
  accountCategory: string
  priorClosingBalance: number
  currentClosingBalance: number
  cashEffect: number
}

export interface CashFlowStatementDto {
  fiscalPeriodId: string
  netIncome: number
  operatingLines: CashFlowLineDto[]
  investingLines: CashFlowLineDto[]
  financingLines: CashFlowLineDto[]
  totalOperating: number
  totalInvesting: number
  totalFinancing: number
  netChangeInCash: number
  actualCashChange: number
  isReconciled: boolean
}
