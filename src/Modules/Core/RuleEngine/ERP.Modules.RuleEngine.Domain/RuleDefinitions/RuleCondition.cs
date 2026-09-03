using ERP.SharedKernel.Domain;

namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions;

/// <summary>
/// Child entity - one AND-combined condition evaluated against the runtime evaluation context.
/// All conditions within one RuleDefinition are AND-combined; OR semantics are achieved by
/// multiple RuleDefinitions sharing a Category and Priority (see RuleEngine/README.md).
/// </summary>
public sealed class RuleCondition : Entity<Guid>
{
    public Guid RuleDefinitionId { get; private set; }

    public string Field { get; private set; } = null!;

    public RuleOperator Operator { get; private set; }

    public string Value { get; private set; } = null!;

    private RuleCondition()
    {
    }

    internal RuleCondition(Guid ruleDefinitionId, string field, RuleOperator @operator, string value)
        : base(Guid.NewGuid())
    {
        RuleDefinitionId = ruleDefinitionId;
        Field = field;
        Operator = @operator;
        Value = value;
    }
}
