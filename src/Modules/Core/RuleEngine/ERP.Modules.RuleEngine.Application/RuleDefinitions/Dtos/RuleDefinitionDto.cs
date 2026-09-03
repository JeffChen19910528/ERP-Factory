namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;

public sealed record RuleConditionDto(Guid Id, string Field, string Operator, string Value);

public sealed record RuleActionDto(Guid Id, string ActionType, string TargetField, string Value);

public sealed record RuleDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    string? Description,
    int Priority,
    int Version,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    string Status,
    IReadOnlyCollection<RuleConditionDto> Conditions,
    IReadOnlyCollection<RuleActionDto> Actions);
