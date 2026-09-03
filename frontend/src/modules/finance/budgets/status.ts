export type StatusSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary'

/**
 * Maps a Budget Definition/Version Status to its Tag severity. Shared by every Budget view so the same
 * Status never reads as a different colour on the List, Detail and analysis pages (CLAUDE.md, "Avoid
 * duplication"). Presentation only - the backend remains the sole authority on which Status is legal.
 */
export function budgetStatusSeverity(status: string): StatusSeverity {
  switch (status) {
    case 'Approved':
      return 'success'
    case 'PendingApproval':
    case 'Revising':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Frozen':
      return 'info'
    case 'Superseded':
      return 'secondary'
    default:
      return 'info'
  }
}
