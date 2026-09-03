import { http } from './http'

/**
 * Thin client for the Workflow module's own instance API. Approve/Reject for any document (starting
 * with Quotation) goes through here, using the `workflowInstanceId` returned on the document's own
 * DTO - never a module-specific approve/reject endpoint (docs/specifications/workflows/ApprovalWorkflow.md).
 */
export const workflowApi = {
  async approve(workflowInstanceId: string, comment?: string): Promise<void> {
    await http.patch(`/api/v1/core/workflow/${workflowInstanceId}/approve`, { comment })
  },
  async reject(workflowInstanceId: string, reason: string): Promise<void> {
    await http.patch(`/api/v1/core/workflow/${workflowInstanceId}/reject`, { reason })
  }
}
