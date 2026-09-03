using ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Mapping;

public static class RuleDefinitionMapping
{
    public static RuleDefinitionDto ToDto(this RuleDefinition definition) => new(
        definition.Id,
        definition.Code,
        definition.Name,
        definition.Category,
        definition.Description,
        definition.Priority,
        definition.Version,
        definition.EffectiveFrom,
        definition.EffectiveTo,
        definition.Status.ToString(),
        definition.Conditions.Select(c => new RuleConditionDto(c.Id, c.Field, c.Operator.ToString(), c.Value)).ToArray(),
        definition.Actions.Select(a => new RuleActionDto(a.Id, a.ActionType, a.TargetField, a.Value)).ToArray());
}
