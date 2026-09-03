/** Mirrors ERP.Modules.Finance.Application.PostingRules.Dtos (backend is the source of truth). */
export interface PostingRuleDto {
  id: string
  eventType: string
  direction?: string | null
  debitAccountId: string
  creditAccountId: string
  isActive: boolean
}

/** Valid EventType values today (Business Rule 10/11, GeneralLedger.md) - the field itself is a free-text
 * string on the backend (same plain-string-discriminator convention as WarehouseTask.SourceReferenceType),
 * these are only the values currently produced by Inventory Finance Readiness. */
export const KNOWN_EVENT_TYPES: string[] = ['InventoryTransactionPosted', 'InventoryValuePosted', 'InventoryCostAdjusted']

export interface CreatePostingRuleRequest {
  eventType: string
  direction?: string | null
  debitAccountId: string
  creditAccountId: string
}

export interface UpdatePostingRuleRequest {
  debitAccountId: string
  creditAccountId: string
}
