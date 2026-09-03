using ERP.Modules.RuleEngine.Domain.RuleDefinitions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions;

/// <summary>
/// Aggregate Root - one persisted, versioned business rule. Tenant-owned (mirrors Workflow's
/// WorkflowDefinition scope: a rule set is a platform/tenant-level configuration shared across
/// the tenant's Companies, not duplicated per Company).
///
/// Conditions are AND-combined within a RuleDefinition; OR semantics are achieved by multiple
/// RuleDefinitions sharing a Category and Priority. Only a Draft RuleDefinition may have its
/// conditions/actions edited. CreateNewVersion() produces a new Draft with Version + 1, copying
/// conditions/actions - the "at most one Active version per Code" invariant is enforced at the
/// Application layer (check-then-create within one unit of work, same pattern as Warehouse's
/// "one default warehouse per company" invariant).
/// </summary>
public sealed class RuleDefinition : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<RuleCondition> _conditions = [];
    private readonly List<RuleAction> _actions = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string Category { get; private set; } = null!;

    public string? Description { get; private set; }

    public int Priority { get; private set; }

    public int Version { get; private set; }

    public DateOnly? EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    public RuleDefinitionStatus Status { get; private set; }

    public IReadOnlyCollection<RuleCondition> Conditions => _conditions.AsReadOnly();

    public IReadOnlyCollection<RuleAction> Actions => _actions.AsReadOnly();

    private RuleDefinition()
    {
    }

    private RuleDefinition(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string category,
        string? description,
        int priority,
        int version,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Category = category;
        Description = description;
        Priority = priority;
        Version = version;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Status = RuleDefinitionStatus.Draft;
        MarkCreated(createdBy);
    }

    public static RuleDefinition Create(
        Guid tenantId,
        string code,
        string name,
        string category,
        string? description,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("RULE_DEFINITION_CODE_REQUIRED", "Rule definition code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("RULE_DEFINITION_NAME_REQUIRED", "Rule definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("RULE_DEFINITION_CATEGORY_REQUIRED", "Rule definition category is required.");
        }

        ValidateEffectiveRange(effectiveFrom, effectiveTo);

        var definition = new RuleDefinition(
            Guid.NewGuid(), tenantId, code.Trim().ToUpperInvariant(), name.Trim(), category.Trim(),
            description?.Trim(), priority, version: 1, effectiveFrom, effectiveTo, createdBy);

        definition.RaiseDomainEvent(new RuleDefinitionCreated(definition.Id, definition.TenantId, definition.Code, definition.Version, definition.Category));
        return definition;
    }

    public void Update(
        string name,
        string category,
        string? description,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        Guid actorId)
    {
        EnsureDraft("RULE_DEFINITION_NOT_DRAFT", "Only a Draft rule definition can be updated.");

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("RULE_DEFINITION_NAME_REQUIRED", "Rule definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("RULE_DEFINITION_CATEGORY_REQUIRED", "Rule definition category is required.");
        }

        ValidateEffectiveRange(effectiveFrom, effectiveTo);

        Name = name.Trim();
        Category = category.Trim();
        Description = description?.Trim();
        Priority = priority;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;

        MarkUpdated(actorId);
        RaiseDomainEvent(new RuleDefinitionUpdated(Id));
    }

    public void AddCondition(string field, RuleOperator @operator, string value, Guid actorId)
    {
        EnsureDraft("RULE_DEFINITION_NOT_DRAFT", "Conditions can only be added to a Draft rule definition.");

        if (string.IsNullOrWhiteSpace(field))
        {
            throw new DomainException("RULE_CONDITION_FIELD_REQUIRED", "Condition field is required.");
        }

        if (value is null)
        {
            throw new DomainException("RULE_CONDITION_VALUE_REQUIRED", "Condition value is required.");
        }

        _conditions.Add(new RuleCondition(Id, field.Trim(), @operator, value));
        MarkUpdated(actorId);
        RaiseDomainEvent(new RuleDefinitionUpdated(Id));
    }

    public void AddAction(string actionType, string targetField, string value, Guid actorId)
    {
        EnsureDraft("RULE_DEFINITION_NOT_DRAFT", "Actions can only be added to a Draft rule definition.");

        if (string.IsNullOrWhiteSpace(actionType))
        {
            throw new DomainException("RULE_ACTION_TYPE_REQUIRED", "Action type is required.");
        }

        if (string.IsNullOrWhiteSpace(targetField))
        {
            throw new DomainException("RULE_ACTION_TARGET_FIELD_REQUIRED", "Action target field is required.");
        }

        if (value is null)
        {
            throw new DomainException("RULE_ACTION_VALUE_REQUIRED", "Action value is required.");
        }

        _actions.Add(new RuleAction(Id, actionType.Trim(), targetField.Trim(), value));
        MarkUpdated(actorId);
        RaiseDomainEvent(new RuleDefinitionUpdated(Id));
    }

    public void ReplaceConditions(IEnumerable<(string Field, RuleOperator Operator, string Value)> conditions, Guid actorId)
    {
        EnsureDraft("RULE_DEFINITION_NOT_DRAFT", "Conditions can only be replaced on a Draft rule definition.");

        _conditions.Clear();
        foreach (var (field, @operator, value) in conditions)
        {
            AddCondition(field, @operator, value, actorId);
        }
    }

    public void ReplaceActions(IEnumerable<(string ActionType, string TargetField, string Value)> actions, Guid actorId)
    {
        EnsureDraft("RULE_DEFINITION_NOT_DRAFT", "Actions can only be replaced on a Draft rule definition.");

        _actions.Clear();
        foreach (var (actionType, targetField, value) in actions)
        {
            AddAction(actionType, targetField, value, actorId);
        }
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (RuleDefinitionStatus.Draft or RuleDefinitionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_INVALID_TRANSITION", "Only a Draft or Inactive rule definition can become Active.");
        }

        if (_conditions.Count == 0)
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_NO_CONDITIONS", "A rule definition requires at least one condition before it can be activated.");
        }

        if (_actions.Count == 0)
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_NO_ACTIONS", "A rule definition requires at least one action before it can be activated.");
        }

        Status = RuleDefinitionStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RuleDefinitionActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != RuleDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_INVALID_TRANSITION", "Only an Active rule definition can become Inactive.");
        }

        Status = RuleDefinitionStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RuleDefinitionDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != RuleDefinitionStatus.Inactive)
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_INVALID_TRANSITION", "Only an Inactive rule definition can be archived.");
        }

        Status = RuleDefinitionStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new RuleDefinitionArchived(Id));
    }

    /// <summary>Produces a new Draft RuleDefinition with the same Code, Version + 1, copying conditions and actions.</summary>
    public RuleDefinition CreateNewVersion(Guid actorId)
    {
        if (Status is not (RuleDefinitionStatus.Active or RuleDefinitionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("RULE_DEFINITION_INVALID_TRANSITION", "A new version can only be created from an Active or Inactive rule definition.");
        }

        var newVersion = new RuleDefinition(
            Guid.NewGuid(), TenantId, Code, Name, Category, Description, Priority, Version + 1,
            EffectiveFrom, EffectiveTo, actorId);

        foreach (var condition in _conditions)
        {
            newVersion._conditions.Add(new RuleCondition(newVersion.Id, condition.Field, condition.Operator, condition.Value));
        }

        foreach (var action in _actions)
        {
            newVersion._actions.Add(new RuleAction(newVersion.Id, action.ActionType, action.TargetField, action.Value));
        }

        RaiseDomainEvent(new RuleDefinitionNewVersionCreated(Id, newVersion.Id, Code, newVersion.Version));
        return newVersion;
    }

    public bool IsEffectiveAsOf(DateOnly date) =>
        (EffectiveFrom is null || EffectiveFrom <= date) && (EffectiveTo is null || EffectiveTo >= date);

    private void EnsureDraft(string errorCode, string message)
    {
        if (Status != RuleDefinitionStatus.Draft)
        {
            throw new BusinessRuleViolationException(errorCode, message);
        }
    }

    private static void ValidateEffectiveRange(DateOnly? effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveFrom is { } from && effectiveTo is { } to && to < from)
        {
            throw new DomainException("RULE_DEFINITION_EFFECTIVE_RANGE_INVALID", "EffectiveTo cannot be before EffectiveFrom.");
        }
    }
}
