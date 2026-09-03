using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Definitions.Events;

public sealed record WorkflowDefinitionCreated(Guid WorkflowDefinitionId, Guid TenantId, string Code, string TargetModule) : DomainEvent;

public sealed record WorkflowDefinitionStepAdded(Guid WorkflowDefinitionId, int Level) : DomainEvent;

public sealed record WorkflowDefinitionDisabled(Guid WorkflowDefinitionId) : DomainEvent;

public sealed record WorkflowDefinitionEnabled(Guid WorkflowDefinitionId) : DomainEvent;
