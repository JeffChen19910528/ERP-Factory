using ERP.SharedKernel.Domain;

namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions;

/// <summary>
/// Child entity - one effect applied when a RuleDefinition's conditions all match
/// (e.g. ActionType "SetValue"/"Reject"/"Cap" against a TargetField).
/// </summary>
public sealed class RuleAction : Entity<Guid>
{
    public Guid RuleDefinitionId { get; private set; }

    public string ActionType { get; private set; } = null!;

    public string TargetField { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private RuleAction()
    {
    }

    internal RuleAction(Guid ruleDefinitionId, string actionType, string targetField, string value)
        : base(Guid.NewGuid())
    {
        RuleDefinitionId = ruleDefinitionId;
        ActionType = actionType;
        TargetField = targetField;
        Value = value;
    }
}
