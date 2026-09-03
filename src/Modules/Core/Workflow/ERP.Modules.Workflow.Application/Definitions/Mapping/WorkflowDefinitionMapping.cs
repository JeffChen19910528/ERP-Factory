using ERP.Modules.Workflow.Application.Definitions.Dtos;
using ERP.Modules.Workflow.Domain.Definitions;

namespace ERP.Modules.Workflow.Application.Definitions.Mapping;

public static class WorkflowDefinitionMapping
{
    public static WorkflowDefinitionDto ToDto(this WorkflowDefinition definition) => new(
        definition.Id,
        definition.Code,
        definition.Name,
        definition.Type.ToString(),
        definition.TargetModule,
        definition.Status.ToString(),
        definition.Steps
            .OrderBy(s => s.Level)
            .Select(s => new WorkflowStepDto(s.Level, s.ApproverRoleId, s.ApproverUserId, s.TimeoutHours))
            .ToArray());
}
