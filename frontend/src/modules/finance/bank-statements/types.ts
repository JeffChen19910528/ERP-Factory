/** Mirrors ERP.Modules.Finance.Application.Bank.Dtos (backend is the source of truth). */
export type BankStatementStatus = 'Imported'

export type BankStatementLineMatchStatus = 'Unmatched' | 'Matched' | 'Adjusted'

export interface BankStatementLineDto {
  id: string
  lineDate: string
  description: string
  amount: number
  externalReference?: string | null
  matchedBankTransactionId?: string | null
  matchStatus: BankStatementLineMatchStatus
}

export interface BankStatementDto {
  id: string
  bankAccountId: string
  statementDate: string
  periodStartDate: string
  periodEndDate: string
  openingBalance: number
  closingBalance: number
  importedFileName: string
  status: BankStatementStatus
  lines: BankStatementLineDto[]
}

export interface ImportBankStatementFields {
  bankAccountId: string
  statementDate: string
  periodStartDate: string
  periodEndDate: string
  openingBalance: number
  closingBalance: number
}

/** Result of one Import - how many rows were imported vs skipped as within-file duplicates (never a hard
 * failure of the whole import for a duplicated line). */
export interface ImportBankStatementResultDto {
  bankStatementId: string
  wasAlreadyImported: boolean
  linesImported: number
  linesSkippedAsDuplicate: number
}
