using ERP.Modules.Finance.Domain.Depreciation;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Depreciation;

/// <summary>
/// Domain aggregate unit tests for <see cref="DepreciationRun"/> - mirrors FixedAssetTests' own pattern
/// (Create/Submit/AttachWorkflowInstance/Post/Reject transition guards and error codes).
/// </summary>
public class DepreciationRunTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly RunDate = new(2026, 2, 1);

    private static IReadOnlyList<DepreciationRunLineInput> OneEligibleLine() =>
    [
        new DepreciationRunLineInput(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1_000m, DepreciationRunLineOutcome.Eligible, null, null)
    ];

    private static DepreciationRun CreateDraft(IReadOnlyList<DepreciationRunLineInput>? lineInputs = null, string runNumber = "DEP-2026-000001") =>
        DepreciationRun.Create(
            TenantId, CompanyId, runNumber, FiscalPeriodId, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [],
            lineInputs ?? OneEligibleLine(), ActorId);

    private static DepreciationRun CreatePendingApproval()
    {
        var run = CreateDraft();
        run.Submit(ActorId);
        return run;
    }

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Throw_When_RunNumberMissing()
    {
        var act = () => DepreciationRun.Create(
            TenantId, CompanyId, " ", FiscalPeriodId, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [], OneEligibleLine(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodIdEmpty()
    {
        var act = () => DepreciationRun.Create(
            TenantId, CompanyId, "DEP-2026-000001", Guid.Empty, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [], OneEligibleLine(),
            ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus_And_SnapshottedLines()
    {
        var lineInputs = OneEligibleLine();

        var run = CreateDraft(lineInputs);

        run.Status.Should().Be(DepreciationRunStatus.Draft);
        run.Lines.Should().ContainSingle();
        run.Lines.Single().DepreciationAmount.Should().Be(lineInputs[0].DepreciationAmount);
        run.Lines.Single().Outcome.Should().Be(DepreciationRunLineOutcome.Eligible);
    }

    [Fact]
    public void Create_Should_TrimRunNumber()
    {
        var run = CreateDraft(runNumber: "  DEP-2026-000002  ");

        run.RunNumber.Should().Be("DEP-2026-000002");
    }

    [Fact]
    public void Create_Should_StoreScopeAssetCategoryId_When_ScopeIsAssetCategory()
    {
        var categoryId = Guid.NewGuid();

        var run = DepreciationRun.Create(
            TenantId, CompanyId, "DEP-2026-000003", FiscalPeriodId, RunDate, DepreciationRunScopeType.AssetCategory, categoryId, [],
            OneEligibleLine(), ActorId);

        run.ScopeType.Should().Be(DepreciationRunScopeType.AssetCategory);
        run.ScopeAssetCategoryId.Should().Be(categoryId);
        run.ScopeAssetIds.Should().BeEmpty();
    }

    [Fact]
    public void Create_Should_StoreScopeAssetIdsCsv_When_ScopeIsExplicitAssets()
    {
        var assetIds = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var run = DepreciationRun.Create(
            TenantId, CompanyId, "DEP-2026-000004", FiscalPeriodId, RunDate, DepreciationRunScopeType.ExplicitAssets, null, assetIds,
            OneEligibleLine(), ActorId);

        run.ScopeType.Should().Be(DepreciationRunScopeType.ExplicitAssets);
        run.ScopeAssetIds.Should().BeEquivalentTo(assetIds);
    }

    // ---------- Submit ----------

    [Fact]
    public void Submit_Should_TransitionDraftToPendingApproval()
    {
        var run = CreateDraft();

        run.Submit(ActorId);

        run.Status.Should().Be(DepreciationRunStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var run = CreatePendingApproval();

        var act = () => run.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_INVALID_TRANSITION");
    }

    // ---------- AttachWorkflowInstance ----------

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_Empty()
    {
        var run = CreateDraft();

        var act = () => run.AttachWorkflowInstance(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_WORKFLOW_INSTANCE_REQUIRED");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_SetWorkflowInstanceId()
    {
        var run = CreateDraft();
        var workflowInstanceId = Guid.NewGuid();

        run.AttachWorkflowInstance(workflowInstanceId, ActorId);

        run.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    // ---------- Post ----------

    [Fact]
    public void Post_Should_Throw_When_NotPendingApproval()
    {
        var run = CreateDraft();

        var act = () => run.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_INVALID_TRANSITION");
    }

    [Fact]
    public void Post_Should_Throw_When_VoucherIdEmpty()
    {
        var run = CreatePendingApproval();

        var act = () => run.Post(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Post_Should_TransitionToPosted()
    {
        var run = CreatePendingApproval();
        var voucherId = Guid.NewGuid();

        run.Post(voucherId, ActorId);

        run.Status.Should().Be(DepreciationRunStatus.Posted);
    }

    [Fact]
    public void Post_Should_Throw_When_CalledTwice_Idempotency()
    {
        // Business Rule 2 (Idempotency): a Domain guard on Status != PendingApproval - a retried Post call has
        // no additional effect, it simply fails loudly rather than double-posting.
        var run = CreatePendingApproval();
        run.Post(Guid.NewGuid(), ActorId);

        var act = () => run.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_INVALID_TRANSITION");
    }

    // ---------- Reject ----------

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var run = CreateDraft();

        var act = () => run.Reject("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var run = CreatePendingApproval();

        var act = () => run.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RUN_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected_And_SetReason()
    {
        var run = CreatePendingApproval();

        run.Reject("Insufficient documentation", ActorId);

        run.Status.Should().Be(DepreciationRunStatus.Rejected);
        run.RejectionReason.Should().Be("Insufficient documentation");
    }

    // ---------- MarkLinePosted / MarkLineFailed ----------

    [Fact]
    public void MarkLinePosted_Should_Throw_When_LineNotFound()
    {
        var run = CreateDraft();

        var act = () => run.MarkLinePosted(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void MarkLinePosted_Should_UpdateLine_Outcome_And_VoucherId()
    {
        var run = CreateDraft();
        var line = run.Lines.Single();
        var voucherId = Guid.NewGuid();
        var periodId = Guid.NewGuid();

        run.MarkLinePosted(line.Id, voucherId, periodId, ActorId);

        line.Outcome.Should().Be(DepreciationRunLineOutcome.Posted);
        line.VoucherId.Should().Be(voucherId);
        line.DepreciationSchedulePeriodId.Should().Be(periodId);
    }

    [Fact]
    public void MarkLineFailed_Should_Throw_When_LineNotFound()
    {
        var run = CreateDraft();

        var act = () => run.MarkLineFailed(Guid.NewGuid(), "reason", ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void MarkLineFailed_Should_UpdateLine_Outcome_And_FailureReason()
    {
        var run = CreateDraft();
        var line = run.Lines.Single();

        run.MarkLineFailed(line.Id, "Fiscal Period closed between Preview and Post", ActorId);

        line.Outcome.Should().Be(DepreciationRunLineOutcome.Failed);
        line.FailureReason.Should().Be("Fiscal Period closed between Preview and Post");
    }
}
