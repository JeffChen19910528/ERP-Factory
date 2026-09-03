using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateRuleDefinition;

namespace ERP.Modules.RuleEngine.Api.Contracts;

public sealed record CreateRuleDefinitionRequest(
    string Code,
    string Name,
    string Category,
    string? Description,
    int Priority,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyCollection<RuleConditionInput> Conditions,
    IReadOnlyCollection<RuleActionInput> Actions);

public sealed record UpdateRuleDefinitionRequest(
    string Name,
    string Category,
    string? Description,
    int Priority,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyCollection<RuleConditionInput> Conditions,
    IReadOnlyCollection<RuleActionInput> Actions);

public sealed record EvaluateRulesRequest(string Category, IReadOnlyDictionary<string, string> Context, DateOnly? AsOfDate);
