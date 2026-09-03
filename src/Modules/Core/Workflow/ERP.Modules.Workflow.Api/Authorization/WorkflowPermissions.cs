namespace ERP.Modules.Workflow.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Workflow Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class WorkflowPermissions
{
    public const string WorkflowAdmin = "Workflow.Admin";
    public const string WorkflowApprove = "Workflow.Approve";
    public const string WorkflowCancel = "Workflow.Cancel";
    public const string WorkflowDefinitionCreate = "Workflow.Definition.Create";
    public const string WorkflowDefinitionRead = "Workflow.Definition.Read";
    public const string WorkflowDefinitionUpdate = "Workflow.Definition.Update";
    public const string WorkflowReject = "Workflow.Reject";
    public const string WorkflowReturn = "Workflow.Return";
    public const string WorkflowSubmit = "Workflow.Submit";
    public const string WorkflowView = "Workflow.View";
}
