namespace ERP.Modules.Workflow.Application.Definitions.Dtos;

public sealed record WorkflowStepDto(int Level, Guid? ApproverRoleId, Guid? ApproverUserId, int? TimeoutHours);

public sealed record WorkflowDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string Type,
    string TargetModule,
    string Status,
    IReadOnlyCollection<WorkflowStepDto> Steps);
