using ERP.Modules.Finance.Domain.Closing;
using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Closing;

public class PeriodClosingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();

    private static readonly IReadOnlyList<(ClosingChecklistItemType ItemType, ClosingChecklistResult Result, string Detail)> AllPassedChecklist =
    [
        (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Passed, "No draft journal entries."),
        (ClosingChecklistItemType.NoDraftOrPendingVouchers, ClosingChecklistResult.Passed, "No draft/pending vouchers."),
        (ClosingChecklistItemType.NoPendingSupplierInvoices, ClosingChecklistResult.Passed, "No pending supplier invoices."),
        (ClosingChecklistItemType.NoPendingCustomerInvoices, ClosingChecklistResult.Passed, "No pending customer invoices."),
        (ClosingChecklistItemType.CashPeriodClosingComplete, ClosingChecklistResult.Passed, "All cash accounts closed."),
        (ClosingChecklistItemType.BankPeriodClosingComplete, ClosingChecklistResult.Passed, "All bank accounts closed."),
        (ClosingChecklistItemType.NoPendingDepreciationRuns, ClosingChecklistResult.Passed, "No pending depreciation runs."),
        (ClosingChecklistItemType.NoPendingFixedAssetTransactions, ClosingChecklistResult.Passed, "No pending fixed asset transactions."),
        (ClosingChecklistItemType.ExchangeDifferencePosted, ClosingChecklistResult.NotApplicable, "Not applicable this sprint."),
        (ClosingChecklistItemType.TaxPostingComplete, ClosingChecklistResult.NotApplicable, "Not applicable this sprint."),
        (ClosingChecklistItemType.RequiredAdjustmentsPosted, ClosingChecklistResult.NotApplicable, "Not applicable this sprint.")
    ];

    private static PeriodClosing CreateDraft(
        ClosingType closingType = ClosingType.PeriodClose,
        IReadOnlyList<(ClosingChecklistItemType, ClosingChecklistResult, string)>? checklist = null,
        string reason = "Month-end close") =>
        PeriodClosing.Create(TenantId, CompanyId, FiscalPeriodId, FiscalYearId, closingType, reason, checklist ?? AllPassedChecklist, ActorId);

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus_And_Checklist()
    {
        var closing = CreateDraft();

        closing.Status.Should().Be(ClosingStatus.Draft);
        closing.ClosingType.Should().Be(ClosingType.PeriodClose);
        closing.FiscalPeriodId.Should().Be(FiscalPeriodId);
        closing.FiscalYearId.Should().Be(FiscalYearId);
        closing.Checklist.Should().HaveCount(AllPassedChecklist.Count);
        closing.HasExceptions.Should().BeFalse();
    }

    [Theory]
    [InlineData(ClosingType.YearClose)]
    [InlineData(ClosingType.YearReopen)]
    public void Create_Should_Throw_When_ClosingTypeNotPeriodKind(ClosingType invalidType)
    {
        var act = () => PeriodClosing.Create(TenantId, CompanyId, FiscalPeriodId, FiscalYearId, invalidType, "reason", AllPassedChecklist, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_TYPE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodIdEmpty()
    {
        var act = () => PeriodClosing.Create(TenantId, CompanyId, Guid.Empty, FiscalYearId, ClosingType.PeriodClose, "reason", AllPassedChecklist, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalYearIdEmpty()
    {
        var act = () => PeriodClosing.Create(TenantId, CompanyId, FiscalPeriodId, Guid.Empty, ClosingType.PeriodClose, "reason", AllPassedChecklist, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_FISCAL_YEAR_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_ReasonMissing()
    {
        var act = () => CreateDraft(reason: " ");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_REASON_REQUIRED");
    }

    // ---------- ApplyChecklistOverride ----------

    [Fact]
    public void ApplyChecklistOverride_Should_Set_OverrideJustification_On_FailedItem()
    {
        var checklist = new List<(ClosingChecklistItemType, ClosingChecklistResult, string)>(AllPassedChecklist);
        checklist[0] = (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Failed, "2 draft entries found.");
        var closing = CreateDraft(checklist: checklist);
        var failedItem = closing.Checklist.Single(i => i.ItemType == ClosingChecklistItemType.NoDraftJournalEntries);

        closing.ApplyChecklistOverride(failedItem.Id, "Approved by controller, will clean up post-close.", ActorId);

        failedItem.OverrideJustification.Should().Be("Approved by controller, will clean up post-close.");
        closing.HasExceptions.Should().BeTrue();
    }

    [Fact]
    public void ApplyChecklistOverride_Should_Throw_When_ItemIsNotFailed()
    {
        var closing = CreateDraft();
        var passedItem = closing.Checklist.First();

        var act = () => closing.ApplyChecklistOverride(passedItem.Id, "justification", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_OVERRIDE_ON_NON_FAILED_ITEM");
    }

    [Fact]
    public void ApplyChecklistOverride_Should_Throw_When_JustificationMissing()
    {
        var checklist = new List<(ClosingChecklistItemType, ClosingChecklistResult, string)>(AllPassedChecklist);
        checklist[0] = (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Failed, "2 draft entries found.");
        var closing = CreateDraft(checklist: checklist);
        var failedItem = closing.Checklist.Single(i => i.ItemType == ClosingChecklistItemType.NoDraftJournalEntries);

        var act = () => closing.ApplyChecklistOverride(failedItem.Id, " ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_OVERRIDE_JUSTIFICATION_REQUIRED");
    }

    [Fact]
    public void ApplyChecklistOverride_Should_Throw_When_UnknownItemId()
    {
        var closing = CreateDraft();

        var act = () => closing.ApplyChecklistOverride(Guid.NewGuid(), "justification", ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void ApplyChecklistOverride_Should_Throw_When_NotDraft()
    {
        var closing = CreateDraft();
        closing.Submit(FiscalPeriodStatus.Open, ActorId);
        var item = closing.Checklist.First();

        var act = () => closing.ApplyChecklistOverride(item.Id, "justification", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    // ---------- Submit ----------

    [Fact]
    public void Submit_Should_Transition_DraftToPendingApproval_When_AllPassedOrNotApplicable()
    {
        var closing = CreateDraft();

        closing.Submit(FiscalPeriodStatus.Open, ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Succeed_When_PeriodClose_And_PredecessorIsLocked()
    {
        var closing = CreateDraft();

        closing.Submit(FiscalPeriodStatus.Locked, ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING_When_PeriodClose_And_AlreadyClosed()
    {
        var closing = CreateDraft(ClosingType.PeriodClose);

        var act = () => closing.Submit(FiscalPeriodStatus.Closed, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING");
    }

    [Fact]
    public void Submit_Should_Succeed_When_PeriodReopen_And_PredecessorIsLocked()
    {
        var closing = CreateDraft(ClosingType.PeriodReopen);

        closing.Submit(FiscalPeriodStatus.Locked, ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Succeed_When_PeriodReopen_And_PredecessorIsClosed()
    {
        var closing = CreateDraft(ClosingType.PeriodReopen);

        closing.Submit(FiscalPeriodStatus.Closed, ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_FISCAL_PERIOD_NOT_CLOSED_FOR_REOPENING_When_PeriodReopen_And_AlreadyOpen()
    {
        var closing = CreateDraft(ClosingType.PeriodReopen);

        var act = () => closing.Submit(FiscalPeriodStatus.Open, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_CLOSED_FOR_REOPENING");
    }

    [Fact]
    public void Submit_Should_Throw_PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS_When_FailedItemHasNoOverride()
    {
        var checklist = new List<(ClosingChecklistItemType, ClosingChecklistResult, string)>(AllPassedChecklist);
        checklist[0] = (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Failed, "2 draft entries found.");
        var closing = CreateDraft(checklist: checklist);

        var act = () => closing.Submit(FiscalPeriodStatus.Open, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS");
    }

    [Fact]
    public void Submit_Should_Succeed_When_FailedItemHasOverride()
    {
        var checklist = new List<(ClosingChecklistItemType, ClosingChecklistResult, string)>(AllPassedChecklist);
        checklist[0] = (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Failed, "2 draft entries found.");
        var closing = CreateDraft(checklist: checklist);
        var failedItem = closing.Checklist.Single(i => i.ItemType == ClosingChecklistItemType.NoDraftJournalEntries);
        closing.ApplyChecklistOverride(failedItem.Id, "Approved by controller.", ActorId);

        closing.Submit(FiscalPeriodStatus.Open, ActorId);

        closing.Status.Should().Be(ClosingStatus.PendingApproval);
        closing.HasExceptions.Should().BeTrue();
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var closing = CreateDraft();
        closing.Submit(FiscalPeriodStatus.Open, ActorId);

        var act = () => closing.Submit(FiscalPeriodStatus.Open, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    // ---------- AttachWorkflowInstance ----------

    [Fact]
    public void AttachWorkflowInstance_Should_Set_WorkflowInstanceId_When_PendingApproval()
    {
        var closing = CreateDraft();
        closing.Submit(FiscalPeriodStatus.Open, ActorId);
        var workflowInstanceId = Guid.NewGuid();

        closing.AttachWorkflowInstance(workflowInstanceId, ActorId);

        closing.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotPendingApproval()
    {
        var closing = CreateDraft();

        var act = () => closing.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_WorkflowInstanceIdEmpty()
    {
        var closing = CreateDraft();
        closing.Submit(FiscalPeriodStatus.Open, ActorId);

        var act = () => closing.AttachWorkflowInstance(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_WORKFLOW_INSTANCE_REQUIRED");
    }

    // ---------- Approve / Execute / Reject ----------

    private static PeriodClosing CreatePendingApproval()
    {
        var closing = CreateDraft();
        closing.Submit(FiscalPeriodStatus.Open, ActorId);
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

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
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

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Execute_Should_Throw_When_AlreadyExecuted_TerminalState()
    {
        var closing = CreatePendingApproval();
        closing.Approve(ActorId);
        closing.Execute(ActorId);

        var act = () => closing.Execute(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_Transition_PendingApprovalToRejected_And_SetReason()
    {
        var closing = CreatePendingApproval();

        closing.Reject("Checklist stale.", ActorId);

        closing.Status.Should().Be(ClosingStatus.Rejected);
        closing.RejectionReason.Should().Be("Checklist stale.");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var closing = CreatePendingApproval();

        var act = () => closing.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var closing = CreateDraft();

        var act = () => closing.Reject("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_Throw_When_AlreadyRejected_TerminalState()
    {
        var closing = CreatePendingApproval();
        closing.Reject("reason", ActorId);

        var act = () => closing.Reject("reason again", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERIOD_CLOSING_INVALID_TRANSITION");
    }
}
