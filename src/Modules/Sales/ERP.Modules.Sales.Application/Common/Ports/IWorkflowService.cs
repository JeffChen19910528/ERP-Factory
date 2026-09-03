namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Starts an approval instance in the Workflow module built in Phase 1
/// (docs/specifications/workflows/ApprovalWorkflow.md: "Business modules must never implement
/// approval logic internally"). Implemented in Infrastructure as an HTTP call to Workflow's own
/// public REST API (module-boundary-standard.md: never a direct repository/DbContext reference
/// across modules), mirroring ICustomerValidationService/IProductValidationService.
/// `documentType` identifies which configured WorkflowDefinition to use (e.g. "QuotationApproval") -
/// resolving it to a WorkflowDefinitionId is an Infrastructure concern (configuration), not something
/// the Application layer should know about.
/// </summary>
public interface IWorkflowService
{
    Task<Guid> StartApprovalAsync(string documentType, string targetModule, string targetEntityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Best-effort: synchronizes the Workflow module's own instance once a Sales-owned approval
    /// aggregate (e.g. SalesOrderApproval) has itself concluded Approved/Rejected, purely so Workflow's
    /// generic pending-approval dashboard reflects the true outcome. The linked WorkflowDefinition is
    /// expected to be configured single-level (MaxLevel=1) for this purpose - see the module README's
    /// Workflow Review - since the real multi-level/parallel decision already happened in Sales.
    /// Failures are logged, not thrown - this is a visibility aid, not the source of truth.
    /// </summary>
    Task ApproveAsync(Guid workflowInstanceId, string? comment, CancellationToken cancellationToken = default);

    Task RejectAsync(Guid workflowInstanceId, string reason, CancellationToken cancellationToken = default);
}
