using ERP.Modules.Workflow.Domain.Definitions;

namespace ERP.Modules.Workflow.Api.Contracts;

public sealed record CreateWorkflowDefinitionRequest(string Code, string Name, WorkflowType Type, string TargetModule);

public sealed record AddWorkflowStepRequest(int Level, Guid? ApproverRoleId, Guid? ApproverUserId, int? TimeoutHours);

public sealed record StartWorkflowInstanceRequest(Guid WorkflowDefinitionId, string TargetModule, string TargetEntityId);

public sealed record ApproveWorkflowInstanceRequest(string? Comment);

public sealed record RejectWorkflowInstanceRequest(string Reason);

public sealed record ReturnWorkflowInstanceRequest(string Reason);
