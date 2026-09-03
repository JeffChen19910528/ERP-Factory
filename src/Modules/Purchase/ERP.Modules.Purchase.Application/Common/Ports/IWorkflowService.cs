namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Starts an approval instance in the Workflow module (business modules must never implement approval
/// logic internally). Implemented in Infrastructure as an HTTP call to Workflow's own public REST API -
/// a separate local copy of Sales' own IWorkflowService per the established no-shared-library convention.
/// `documentType` identifies which configured WorkflowDefinition to use (e.g. "PurchaseRequestApproval").
/// </summary>
public interface IWorkflowService
{
    Task<Guid> StartApprovalAsync(string documentType, string targetModule, string targetEntityId, CancellationToken cancellationToken = default);
}
