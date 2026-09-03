/** Mirrors ERP.Modules.Finance.Application.Budget.Dtos (backend is the source of truth). */

/** BudgetScenario - a small fixed Domain-layer classification vocabulary, not master data
 * (BudgetManagement.md, Business Rule 1). */
export type BudgetScenario = 'Baseline' | 'Optimistic' | 'Pessimistic' | 'Revised'

export const BUDGET_SCENARIOS: BudgetScenario[] = ['Baseline', 'Optimistic', 'Pessimistic', 'Revised']

export type BudgetDefinitionStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Frozen' | 'Revising'

export const BUDGET_DEFINITION_STATUSES: BudgetDefinitionStatus[] = [
  'Draft',
  'PendingApproval',
  'Approved',
  'Rejected',
  'Frozen',
  'Revising'
]

export type BudgetVersionStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected' | 'Frozen' | 'Superseded'

/** BudgetCategory - optional per Line, defaults to Other (Business Rule 11). */
export type BudgetCategory = 'Other' | 'OperatingExpense' | 'CapitalExpenditure' | 'Revenue'

export const BUDGET_CATEGORIES: BudgetCategory[] = ['Other', 'OperatingExpense', 'CapitalExpenditure', 'Revenue']

export interface BudgetLineDto {
  id: string
  accountId: string
  fiscalPeriodId: string
  departmentId?: string | null
  costCenter?: string | null
  project?: string | null
  currencyId?: string | null
  amount: number
  category: BudgetCategory
}

export interface BudgetVersionDto {
  id: string
  versionNumber: number
  status: BudgetVersionStatus
  isCurrent: boolean
  createdFromVersionId?: string | null
  totalAmount: number
  lines: BudgetLineDto[]
}

export interface BudgetDefinitionDto {
  id: string
  name: string
  fiscalYearId: string
  scenario: BudgetScenario
  status: BudgetDefinitionStatus
  description?: string | null
  workflowInstanceId?: string | null
  rejectionReason?: string | null
  currentVersionId: string
  currentVersionNumber: number
  currentVersionTotalAmount: number
  versions: BudgetVersionDto[]
}

/** Line payload shared by AddBudgetLine and the bulk AllocateLines command, so both funnel through one
 * identical set of backend invariants (Business Rule 4). */
export interface BudgetLineRequest {
  accountId: string
  fiscalPeriodId: string
  departmentId?: string | null
  costCenter?: string | null
  project?: string | null
  currencyId?: string | null
  amount: number
  category: BudgetCategory
}

export interface CreateBudgetDefinitionRequest {
  name: string
  fiscalYearId: string
  scenario: BudgetScenario
  description?: string | null
}

export interface AddBudgetLineRequest {
  line: BudgetLineRequest
}

export interface AllocateBudgetLinesRequest {
  lines: BudgetLineRequest[]
}

/** Actual always comes from the LedgerBalance projection alone, signed in the Account's own
 * normal-balance direction - never a second aggregation of Journal Entries (Business Rule 8). */
export interface BudgetVsActualRowDto {
  accountId: string
  accountCode: string
  accountName: string
  accountGroup: string
  budgetAmount: number
  actualAmount: number
}

export interface BudgetVsActualDto {
  budgetDefinitionId: string
  budgetVersionId: string
  versionNumber: number
  rows: BudgetVsActualRowDto[]
  totalBudgetAmount: number
  totalActualAmount: number
}

export interface BudgetUtilizationRowDto extends BudgetVsActualRowDto {
  utilizationPercentage: number
}

export interface BudgetUtilizationDto {
  budgetDefinitionId: string
  budgetVersionId: string
  versionNumber: number
  rows: BudgetUtilizationRowDto[]
  totalBudgetAmount: number
  totalActualAmount: number
  totalUtilizationPercentage: number
}

export interface BudgetVarianceRowDto extends BudgetVsActualRowDto {
  varianceAmount: number
  variancePercentage: number
}

export interface BudgetVarianceDto {
  budgetDefinitionId: string
  budgetVersionId: string
  versionNumber: number
  rows: BudgetVarianceRowDto[]
  totalBudgetAmount: number
  totalActualAmount: number
  totalVarianceAmount: number
  totalVariancePercentage: number
}
