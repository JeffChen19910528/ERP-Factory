using ERP.Modules.Workflow.Domain.Definitions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Workflow.Domain.Definitions;

/// <summary>
/// Aggregate Root per specifications/workflows/ApprovalWorkflow.md. Business modules must never
/// implement approval logic internally - they configure a WorkflowDefinition and submit
/// WorkflowInstances against it.
/// </summary>
public sealed class WorkflowDefinition : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<WorkflowStepDefinition> _steps = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public WorkflowType Type { get; private set; }

    public string TargetModule { get; private set; } = null!;

    public WorkflowDefinitionStatus Status { get; private set; }

    public IReadOnlyCollection<WorkflowStepDefinition> Steps => _steps.AsReadOnly();

    private WorkflowDefinition()
    {
    }

    private WorkflowDefinition(Guid id, Guid tenantId, string code, string name, WorkflowType type, string targetModule, Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Type = type;
        TargetModule = targetModule;
        Status = WorkflowDefinitionStatus.Active;
        MarkCreated(createdBy);
    }

    public static WorkflowDefinition Create(Guid tenantId, string code, string name, WorkflowType type, string targetModule, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("WORKFLOW_CODE_REQUIRED", "Workflow code is required.");
        }

        if (string.IsNullOrWhiteSpace(targetModule))
        {
            throw new DomainException("WORKFLOW_TARGET_MODULE_REQUIRED", "Target module is required.");
        }

        var definition = new WorkflowDefinition(Guid.NewGuid(), tenantId, code.Trim(), name.Trim(), type, targetModule.Trim(), createdBy);
        definition.RaiseDomainEvent(new WorkflowDefinitionCreated(definition.Id, definition.TenantId, definition.Code, definition.TargetModule));
        return definition;
    }

    public void AddStep(int level, Guid? approverRoleId, Guid? approverUserId, int? timeoutHours, Guid actorId)
    {
        if (level < 1)
        {
            throw new DomainException("WORKFLOW_STEP_LEVEL_INVALID", "Step level must be 1 or greater.");
        }

        if (approverRoleId is null && approverUserId is null)
        {
            throw new DomainException("WORKFLOW_STEP_APPROVER_REQUIRED", "A step requires either an approver Role or an approver User.");
        }

        if (_steps.Any(s => s.Level == level))
        {
            throw new BusinessRuleViolationException("WORKFLOW_STEP_LEVEL_DUPLICATE", $"Step level {level} already exists.");
        }

        _steps.Add(new WorkflowStepDefinition(Id, level, approverRoleId, approverUserId, timeoutHours));
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowDefinitionStepAdded(Id, level));
    }

    public void Disable(Guid actorId)
    {
        if (Status != WorkflowDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("WORKFLOW_DEFINITION_INVALID_TRANSITION", "Only an Active workflow definition can be disabled.");
        }

        Status = WorkflowDefinitionStatus.Disabled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowDefinitionDisabled(Id));
    }

    public void Enable(Guid actorId)
    {
        if (Status != WorkflowDefinitionStatus.Disabled)
        {
            throw new BusinessRuleViolationException("WORKFLOW_DEFINITION_INVALID_TRANSITION", "Only a Disabled workflow definition can be enabled.");
        }

        Status = WorkflowDefinitionStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowDefinitionEnabled(Id));
    }

    public int MaxLevel() => _steps.Count == 0 ? 0 : _steps.Max(s => s.Level);
}
