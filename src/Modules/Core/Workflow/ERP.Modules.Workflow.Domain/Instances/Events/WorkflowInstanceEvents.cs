using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Instances.Events;

public sealed record WorkflowInstanceCreated(Guid WorkflowInstanceId, Guid WorkflowDefinitionId, string TargetModule, string TargetEntityId) : DomainEvent;

public sealed record WorkflowInstanceSubmitted(Guid WorkflowInstanceId) : DomainEvent;

public sealed record WorkflowInstanceApproved(Guid WorkflowInstanceId, int Level, bool IsFinal) : DomainEvent;

public sealed record WorkflowInstanceRejected(Guid WorkflowInstanceId, string? Reason) : DomainEvent;

public sealed record WorkflowInstanceReturned(Guid WorkflowInstanceId, string? Reason) : DomainEvent;

public sealed record WorkflowInstanceCancelled(Guid WorkflowInstanceId) : DomainEvent;

public sealed record WorkflowInstanceCompleted(Guid WorkflowInstanceId) : DomainEvent;
