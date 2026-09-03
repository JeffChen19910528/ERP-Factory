namespace ERP.Modules.Inventory.Application.Common.Ports;

/// <summary>
/// Starts an approval instance in the Workflow module (business modules must never implement approval
/// logic internally). Implemented in Infrastructure as an HTTP call to Workflow's own public REST API -
/// a separate local copy of Purchase/Sales' own IWorkflowService per the established no-shared-library
/// convention (module-boundary-standard.md). `documentType` identifies which configured
/// WorkflowDefinition to use (e.g. "CycleCountApproval").
/// </summary>
public interface IWorkflowService
{
    Task<Guid> StartApprovalAsync(string documentType, string targetModule, string targetEntityId, CancellationToken cancellationToken = default);
}
