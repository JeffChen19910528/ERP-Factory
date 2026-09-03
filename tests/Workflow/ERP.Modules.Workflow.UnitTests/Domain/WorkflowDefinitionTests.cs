using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Workflow.UnitTests.Domain;

public class WorkflowDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static WorkflowDefinition CreateDefinition() =>
        WorkflowDefinition.Create(TenantId, "SALES_APPROVAL", "Sales Approval", WorkflowType.Sequential, "Sales", ActorId);

    [Fact]
    public void Create_Should_CreateActiveDefinition()
    {
        var definition = CreateDefinition();

        definition.Status.Should().Be(WorkflowDefinitionStatus.Active);
        definition.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "WorkflowDefinitionCreated");
    }

    [Fact]
    public void AddStep_Should_AddStepInLevelOrder()
    {
        var definition = CreateDefinition();

        definition.AddStep(1, Guid.NewGuid(), null, 24, ActorId);
        definition.AddStep(2, Guid.NewGuid(), null, 48, ActorId);

        definition.Steps.Should().HaveCount(2);
        definition.MaxLevel().Should().Be(2);
    }

    [Fact]
    public void AddStep_Should_Throw_When_NoApproverSpecified()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddStep(1, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WORKFLOW_STEP_APPROVER_REQUIRED");
    }

    [Fact]
    public void AddStep_Should_Throw_When_LevelDuplicated()
    {
        var definition = CreateDefinition();
        definition.AddStep(1, Guid.NewGuid(), null, null, ActorId);

        var act = () => definition.AddStep(1, Guid.NewGuid(), null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_STEP_LEVEL_DUPLICATE");
    }

    [Fact]
    public void Disable_Then_Enable_Should_RoundTripStatus()
    {
        var definition = CreateDefinition();

        definition.Disable(ActorId);
        definition.Status.Should().Be(WorkflowDefinitionStatus.Disabled);

        definition.Enable(ActorId);
        definition.Status.Should().Be(WorkflowDefinitionStatus.Active);
    }

    [Fact]
    public void Disable_Should_Throw_When_AlreadyDisabled()
    {
        var definition = CreateDefinition();
        definition.Disable(ActorId);

        var act = () => definition.Disable(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_DEFINITION_INVALID_TRANSITION");
    }
}
