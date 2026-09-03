namespace ERP.Modules.Workflow.Application.Instances.Dtos;

public sealed record WorkflowHistoryEntryDto(string FromState, string ToState, string Action, Guid ActorId, string? Comment, DateTimeOffset OccurredAt);

public sealed record WorkflowInstanceDto(
    Guid Id,
    Guid WorkflowDefinitionId,
    string TargetModule,
    string TargetEntityId,
    string State,
    int CurrentLevel,
    int MaxLevel,
    IReadOnlyCollection<WorkflowHistoryEntryDto> History);
