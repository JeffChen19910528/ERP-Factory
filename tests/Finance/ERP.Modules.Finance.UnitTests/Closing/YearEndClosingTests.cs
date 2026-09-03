using ERP.Modules.Finance.Domain.Closing;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Closing;

public class YearEndClosingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();

    private static YearEndClosing CreateDraft(ClosingType closingType = ClosingType.YearClose, string reason = "Year-end close") =>
        YearEndClosing.Create(TenantId, CompanyId, FiscalYearId, closingType, reason, ActorId);

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus()
    {
        var closing = CreateDraft();

        closing.Status.Should().Be(ClosingStatus.Draft);
        closing.ClosingType.Should().Be(ClosingType.YearClose);
        closing.FiscalYearId.Should().Be(FiscalYearId);
    }

    [Theory]
    [InlineData(ClosingType.PeriodClose)]
    [InlineData(ClosingType.PeriodReopen)]
    public void Create_Should_Throw_When_ClosingTypeNotYearKind(ClosingType invalidType)
    {
        var act = () => YearEndClosing.Create(TenantId, CompanyId, FiscalYearId, invalidType, "reason", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_TYPE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalYearIdEmpty()
    {
        var act = () => YearEndClosing.Create(TenantId, CompanyId, Guid.Empty, ClosingType.YearClose, "reason", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_FISCAL_YEAR_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_ReasonMissing()
    {
        var act = () => CreateDraft(reason: " ");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_REASON_REQUIRED");
    }

    // ---------- Submit ----------

    [Fact]
    public void Submit_Should_Transition_DraftToPendingApproval()
    {
        var closing = CreateDraft();

        closing.Submit(ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var closing = CreateDraft();
        closing.Submit(ActorId);

        var act = () => closing.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    // ---------- AttachWorkflowInstance ----------

    [Fact]
    public void AttachWorkflowInstance_Should_Set_WorkflowInstanceId_When_PendingApproval()
    {
        var closing = CreateDraft();
        closing.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        closing.AttachWorkflowInstance(workflowInstanceId, ActorId);

        closing.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotPendingApproval()
    {
        var closing = CreateDraft();

        var act = () => closing.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_WorkflowInstanceIdEmpty()
    {
        var closing = CreateDraft();
        closing.Submit(ActorId);

        var act = () => closing.AttachWorkflowInstance(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_WORKFLOW_INSTANCE_REQUIRED");
    }

    // ---------- Approve / Execute / Reject ----------

    private static YearEndClosing CreatePendingApproval(ClosingType closingType = ClosingType.YearClose)
    {
        var closing = CreateDraft(closingType);
        closing.Submit(ActorId);
        closing.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        return closing;
    }

    [Fact]
    public void Approve_Should_Transition_PendingApprovalToApproved()
    {
        var closing = CreatePendingApproval();

        closing.Approve(ActorId);

        closing.Status.Should().Be(ClosingStatus.Approved);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var closing = CreateDraft();

        var act = () => closing.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Execute_Should_Transition_ApprovedToExecuted()
    {
        var closing = CreatePendingApproval();
        closing.Approve(ActorId);

        closing.Execute(ActorId);

        closing.Status.Should().Be(ClosingStatus.Executed);
    }

    [Fact]
    public void Execute_Should_Throw_When_NotApproved()
    {
        var closing = CreatePendingApproval();

        var act = () => closing.Execute(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Execute_Should_Throw_When_AlreadyExecuted_TerminalState()
    {
        var closing = CreatePendingApproval();
        closing.Approve(ActorId);
        closing.Execute(ActorId);

        var act = () => closing.Execute(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_Transition_PendingApprovalToRejected_And_SetReason()
    {
        var closing = CreatePendingApproval();

        closing.Reject("Not all periods closed.", ActorId);

        closing.Status.Should().Be(ClosingStatus.Rejected);
        closing.RejectionReason.Should().Be("Not all periods closed.");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var closing = CreatePendingApproval();

        var act = () => closing.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_Throw_When_AlreadyRejected_TerminalState()
    {
        var closing = CreatePendingApproval();
        closing.Reject("reason", ActorId);

        var act = () => closing.Reject("reason again", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "YEAR_END_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void YearReopen_Lifecycle_Should_Reach_Executed()
    {
        var closing = CreatePendingApproval(ClosingType.YearReopen);
        closing.Approve(ActorId);

        closing.Execute(ActorId);

        closing.Status.Should().Be(ClosingStatus.Executed);
        closing.ClosingType.Should().Be(ClosingType.YearReopen);
    }
}
