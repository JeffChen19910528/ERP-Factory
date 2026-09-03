/** Mirrors ERP.Modules.Finance.Application.JournalEntries.Dtos (backend is the source of truth). */
export type JournalEntryStatus = 'Draft' | 'Posted' | 'Reversed'

export const JOURNAL_ENTRY_STATUSES: JournalEntryStatus[] = ['Draft', 'Posted', 'Reversed']

/** Mirrors ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType. Reversal is system-reserved - never
 * offered as a Create option (JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED). */
export type JournalEntryType = 'General' | 'Adjustment' | 'Opening' | 'Closing' | 'Reversal'

export const JOURNAL_ENTRY_TYPES: JournalEntryType[] = ['General', 'Adjustment', 'Opening', 'Closing', 'Reversal']

export const CREATABLE_JOURNAL_ENTRY_TYPES: JournalEntryType[] = ['General', 'Adjustment', 'Opening', 'Closing']

export interface JournalEntryLineDto {
  id: string
  accountId: string
  debitAmount: number
  creditAmount: number
  currencyId?: string | null
  description?: string | null
}

export interface JournalEntryDto {
  id: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  status: JournalEntryStatus
  journalType: JournalEntryType
  totalDebit: number
  totalCredit: number
  lines: JournalEntryLineDto[]
}

export interface JournalEntryLineRequest {
  accountId: string
  debitAmount: number
  creditAmount: number
  currencyId?: string | null
  description?: string | null
}

export interface CreateJournalEntryRequest {
  fiscalPeriodId: string
  postingDate: string
  description: string
  sourceReferenceType?: string | null
  sourceReferenceId?: string | null
  lines: JournalEntryLineRequest[]
  journalType?: JournalEntryType | null
}

export interface ReverseJournalEntryRequest {
  reversalPostingDate: string
}

export interface JournalRegisterRowDto {
  id: string
  fiscalPeriodId: string
  postingDate: string
  description: string
  journalType: JournalEntryType
  status: JournalEntryStatus
  totalDebit: number
  totalCredit: number
}

export interface JournalRegisterDto {
  rows: JournalRegisterRowDto[]
  totalDebit: number
  totalCredit: number
  count: number
}

/** Financial Reports sprint (docs/specifications/usecases/finance/FinancialReports.md) - one posted Journal
 * Entry Line referencing the report's own Account, with a running balance. journalEntryId is null for the
 * synthetic "Opening Balance" row returned when no Lines match (Edge Cases). */
export interface GeneralLedgerDetailRowDto {
  journalEntryId?: string | null
  postingDate?: string | null
  journalType?: JournalEntryType | null
  description: string
  debitAmount: number
  creditAmount: number
  runningBalance: number
}

export interface GeneralLedgerDetailDto {
  accountId: string
  accountCode: string
  accountName: string
  fiscalPeriodId: string
  openingBalance: number
  rows: GeneralLedgerDetailRowDto[]
  closingBalance: number
}
