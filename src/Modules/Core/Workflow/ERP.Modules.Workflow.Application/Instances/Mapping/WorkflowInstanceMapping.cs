using ERP.Modules.Workflow.Application.Instances.Dtos;
using ERP.Modules.Workflow.Domain.Instances;

namespace ERP.Modules.Workflow.Application.Instances.Mapping;

public static class WorkflowInstanceMapping
{
    public static WorkflowInstanceDto ToDto(this WorkflowInstance instance) => new(
        instance.Id,
        instance.WorkflowDefinitionId,
        instance.TargetModule,
        instance.TargetEntityId,
        instance.State.ToString(),
        instance.CurrentLevel,
        instance.MaxLevel,
        instance.History
            .OrderBy(h => h.OccurredAt)
            .Select(h => new WorkflowHistoryEntryDto(h.FromState.ToString(), h.ToState.ToString(), h.Action, h.ActorId, h.Comment, h.OccurredAt))
            .ToArray());
}
