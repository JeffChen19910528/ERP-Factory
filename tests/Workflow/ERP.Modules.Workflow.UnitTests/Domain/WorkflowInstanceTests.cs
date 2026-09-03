using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Workflow.UnitTests.Domain;

public class WorkflowInstanceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid DefinitionId = Guid.NewGuid();

    private static WorkflowInstance CreateInstance(int maxLevel = 1) =>
        WorkflowInstance.Create(TenantId, DefinitionId, "Sales", "SO-2026-000001", maxLevel, ActorId);

    [Fact]
    public void Create_Should_StartInDraft()
    {
        var instance = CreateInstance();

        instance.State.Should().Be(WorkflowState.Draft);
        instance.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "WorkflowInstanceCreated");
    }

    [Fact]
    public void Submit_Should_MoveDirectlyToPendingApproval()
    {
        var instance = CreateInstance();

        instance.Submit(ActorId);

        instance.State.Should().Be(WorkflowState.PendingApproval);
        instance.CurrentLevel.Should().Be(1);
        instance.History.Should().HaveCount(2);
    }

    [Fact]
    public void Approve_Should_TransitionToApproved_When_SingleLevel()
    {
        var instance = CreateInstance(maxLevel: 1);
        instance.Submit(ActorId);

        instance.Approve(ActorId, "looks good");

        instance.State.Should().Be(WorkflowState.Approved);
    }

    [Fact]
    public void Approve_Should_AdvanceLevel_When_MultiLevel_And_NotFinal()
    {
        var instance = CreateInstance(maxLevel: 2);
        instance.Submit(ActorId);

        instance.Approve(ActorId);

        instance.State.Should().Be(WorkflowState.PendingApproval);
        instance.CurrentLevel.Should().Be(2);
    }

    [Fact]
    public void Approve_Should_TransitionToApproved_When_MultiLevel_And_Final()
    {
        var instance = CreateInstance(maxLevel: 2);
        instance.Submit(ActorId);
        instance.Approve(ActorId);

        instance.Approve(ActorId);

        instance.State.Should().Be(WorkflowState.Approved);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var instance = CreateInstance();

        var act = () => instance.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected()
    {
        var instance = CreateInstance();
        instance.Submit(ActorId);

        instance.Reject(ActorId, "insufficient budget");

        instance.State.Should().Be(WorkflowState.Rejected);
    }

    [Fact]
    public void Return_Should_TransitionToReturned()
    {
        var instance = CreateInstance();
        instance.Submit(ActorId);

        instance.Return(ActorId, "missing attachment");

        instance.State.Should().Be(WorkflowState.Returned);
    }

    [Fact]
    public void Resubmit_Should_TransitionBackToDraft_When_Rejected()
    {
        var instance = CreateInstance();
        instance.Submit(ActorId);
        instance.Reject(ActorId, "reason");

        instance.Resubmit(ActorId);

        instance.State.Should().Be(WorkflowState.Draft);
        instance.CurrentLevel.Should().Be(0);
    }

    [Fact]
    public void Resubmit_Should_Throw_When_NotRejectedOrReturned()
    {
        var instance = CreateInstance();

        var act = () => instance.Resubmit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var instance = CreateInstance();
        instance.Submit(ActorId);
        instance.Approve(ActorId);
        instance.Complete(ActorId);

        var act = () => instance.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_INVALID_TRANSITION");
    }

    [Fact]
    public void Complete_Should_Throw_When_NotApproved()
    {
        var instance = CreateInstance();

        var act = () => instance.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WORKFLOW_INVALID_TRANSITION");
    }

    [Fact]
    public void FullApprovalFlow_Should_ReachCompleted()
    {
        var instance = CreateInstance();

        instance.Submit(ActorId);
        instance.Approve(ActorId);
        instance.Complete(ActorId);

        instance.State.Should().Be(WorkflowState.Completed);
    }
}
