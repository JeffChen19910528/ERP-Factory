using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.RuleEngine.UnitTests.Domain;

public class RuleDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static RuleDefinition CreateDefinition() =>
        RuleDefinition.Create(TenantId, "sales-discount", "Sales Discount Cap", "Sales.Discount", "Caps line discount", 10, null, null, ActorId);

    private static RuleDefinition CreateActivatableDefinition()
    {
        var definition = CreateDefinition();
        definition.AddCondition("CustomerCategory", RuleOperator.Equals, "VIP", ActorId);
        definition.AddAction("Cap", "LineDiscountPercentage", "20", ActorId);
        return definition;
    }

    [Fact]
    public void Create_Should_CreateDraftDefinition_WithVersion1()
    {
        var definition = CreateDefinition();

        definition.Code.Should().Be("SALES-DISCOUNT");
        definition.Version.Should().Be(1);
        definition.Status.Should().Be(RuleDefinitionStatus.Draft);
        definition.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "RuleDefinitionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => RuleDefinition.Create(TenantId, "  ", "Name", "Category", null, 1, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RULE_DEFINITION_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_EffectiveToBeforeEffectiveFrom()
    {
        var act = () => RuleDefinition.Create(
            TenantId, "code", "Name", "Category", null, 1,
            new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RULE_DEFINITION_EFFECTIVE_RANGE_INVALID");
    }

    [Fact]
    public void AddCondition_Should_Throw_When_NotDraft()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var act = () => definition.AddCondition("Field", RuleOperator.Equals, "Value", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void AddAction_Should_Throw_When_NotDraft()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var act = () => definition.AddAction("SetValue", "Field", "Value", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var act = () => definition.Update("New Name", "Category", null, 5, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void Activate_Should_Throw_When_NoConditions()
    {
        var definition = CreateDefinition();
        definition.AddAction("Cap", "Field", "20", ActorId);

        var act = () => definition.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NO_CONDITIONS");
    }

    [Fact]
    public void Activate_Should_Throw_When_NoActions()
    {
        var definition = CreateDefinition();
        definition.AddCondition("Field", RuleOperator.Equals, "Value", ActorId);

        var act = () => definition.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NO_ACTIONS");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var definition = CreateActivatableDefinition();

        definition.Activate(ActorId);
        definition.Status.Should().Be(RuleDefinitionStatus.Active);

        definition.Deactivate(ActorId);
        definition.Status.Should().Be(RuleDefinitionStatus.Inactive);

        definition.Archive(ActorId);
        definition.Status.Should().Be(RuleDefinitionStatus.Archived);
        definition.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Deactivate_Should_Throw_When_NotActive()
    {
        var definition = CreateActivatableDefinition();

        var act = () => definition.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var act = () => definition.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateNewVersion_Should_Throw_When_Draft()
    {
        var definition = CreateActivatableDefinition();

        var act = () => definition.CreateNewVersion(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateNewVersion_Should_CopyConditionsAndActions_WithIncrementedVersion()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var newVersion = definition.CreateNewVersion(ActorId);

        newVersion.Code.Should().Be(definition.Code);
        newVersion.Version.Should().Be(2);
        newVersion.Status.Should().Be(RuleDefinitionStatus.Draft);
        newVersion.Conditions.Should().HaveCount(1);
        newVersion.Actions.Should().HaveCount(1);
        newVersion.Id.Should().NotBe(definition.Id);
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "RuleDefinitionNewVersionCreated");
    }

    [Fact]
    public void IsEffectiveAsOf_Should_RespectEffectiveDateRange()
    {
        var definition = RuleDefinition.Create(
            TenantId, "code", "Name", "Category", null, 1,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), ActorId);

        definition.IsEffectiveAsOf(new DateOnly(2026, 3, 1)).Should().BeTrue();
        definition.IsEffectiveAsOf(new DateOnly(2025, 12, 31)).Should().BeFalse();
        definition.IsEffectiveAsOf(new DateOnly(2026, 7, 1)).Should().BeFalse();
    }

    [Fact]
    public void IsEffectiveAsOf_Should_ReturnTrue_When_NoDateBoundsSet()
    {
        var definition = CreateDefinition();

        definition.IsEffectiveAsOf(new DateOnly(2100, 1, 1)).Should().BeTrue();
    }

    [Fact]
    public void ReplaceConditions_Should_Throw_When_NotDraft()
    {
        var definition = CreateActivatableDefinition();
        definition.Activate(ActorId);

        var act = () => definition.ReplaceConditions([("Field", RuleOperator.Equals, "Value")], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RULE_DEFINITION_NOT_DRAFT");
    }
}
