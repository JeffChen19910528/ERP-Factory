export type StatusSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary'

/**
 * Maps a PeriodClosing/YearEndClosing Status to its Tag severity. Shared by every Closing view so the same
 * Status never reads as a different colour on the Dashboard, Detail and History pages (CLAUDE.md, "Avoid
 * duplication"). Presentation only - the backend remains the sole authority on which Status transition is
 * legal.
 */
export function closingStatusSeverity(status: string): StatusSeverity {
  switch (status) {
    case 'Executed':
      return 'success'
    case 'PendingApproval':
    case 'Approved':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Draft':
      return 'info'
    default:
      return 'secondary'
  }
}

/** Maps a Closing Checklist item Result to its Tag severity - Failed is always danger, NotApplicable is
 * always neutral, regardless of whether it belongs to a live preview or a persisted snapshot row. */
export function checklistResultSeverity(result: string): StatusSeverity {
  switch (result) {
    case 'Passed':
      return 'success'
    case 'Failed':
      return 'danger'
    case 'NotApplicable':
      return 'secondary'
    default:
      return 'secondary'
  }
}
