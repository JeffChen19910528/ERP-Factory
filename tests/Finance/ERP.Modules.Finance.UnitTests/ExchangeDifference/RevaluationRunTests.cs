using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.ExchangeDifference;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.ExchangeDifference;

/// <summary>
/// Domain aggregate unit tests for <see cref="RevaluationRun"/>/<see cref="RevaluationResult"/> - mirrors
/// DepreciationRunTests' own pattern (Create/Submit/Post/Reject/Reverse transition guards and error codes).
/// </summary>
public class RevaluationRunTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid GainAccountId = Guid.NewGuid();
    private static readonly Guid LossAccountId = Guid.NewGuid();
    private static readonly DateOnly RevaluationDate = new(2026, 2, 28);

    private static RevaluationResultInput OneEligibleResult(Guid? accountId = null) => new(
        accountId ?? Guid.NewGuid(), Guid.NewGuid(), FiscalPeriodId, AccountGroup.Asset, 1000m, 1.10m, 1.20m, 1100m, 1200m, 100m,
        ExchangeDifferenceOutcome.Gain, RevaluationResultOutcome.Eligible, null, null, null, null);

    private static RevaluationRun CreateDraft(
        IReadOnlyList<RevaluationResultInput>? resultInputs = null, string runNumber = "FXR-2026-000001",
        RevaluationScopeType scopeType = RevaluationScopeType.AllForeignCurrencyAccounts) =>
        RevaluationRun.Create(
            TenantId, CompanyId, runNumber, ExchangeDifferenceType.Unrealized, FiscalPeriodId, RevaluationDate, scopeType, null, [],
            GainAccountId, LossAccountId, resultInputs ?? [OneEligibleResult()], ActorId);

    private static RevaluationRun CreatePendingApproval()
    {
        var run = CreateDraft();
        run.Submit(ActorId);
        return run;
    }

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Throw_When_RunNumberMissing()
    {
        var act = () => RevaluationRun.Create(
            TenantId, CompanyId, " ", ExchangeDifferenceType.Unrealized, FiscalPeriodId, RevaluationDate,
            RevaluationScopeType.AllForeignCurrencyAccounts, null, [], GainAccountId, LossAccountId, [OneEligibleResult()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REVALUATION_RUN_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodIdEmpty()
    {
        var act = () => RevaluationRun.Create(
            TenantId, CompanyId, "FXR-2026-000001", ExchangeDifferenceType.Unrealized, Guid.Empty, RevaluationDate,
            RevaluationScopeType.AllForeignCurrencyAccounts, null, [], GainAccountId, LossAccountId, [OneEligibleResult()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REVALUATION_RUN_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_ExchangeAccountsMissing()
    {
        var act = () => RevaluationRun.Create(
            TenantId, CompanyId, "FXR-2026-000001", ExchangeDifferenceType.Unrealized, FiscalPeriodId, RevaluationDate,
            RevaluationScopeType.AllForeignCurrencyAccounts, null, [], Guid.Empty, LossAccountId, [OneEligibleResult()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REVALUATION_RUN_EXCHANGE_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus_And_SnapshottedResults()
    {
        var resultInputs = new[] { OneEligibleResult() };

        var run = CreateDraft(resultInputs);

        run.Status.Should().Be(RevaluationRunStatus.Draft);
        run.Results.Should().ContainSingle();
        run.Results.Single().ExchangeDifferenceAmount.Should().Be(resultInputs[0].ExchangeDifferenceAmount);
        run.Results.Single().Outcome.Should().Be(RevaluationResultOutcome.Eligible);
    }

    [Fact]
    public void Create_Should_TrimRunNumber()
    {
        var run = CreateDraft(runNumber: "  FXR-2026-000002  ");

        run.RunNumber.Should().Be("FXR-2026-000002");
    }

    // ---------- EnsureScopeMatchesDifferenceType ----------

    [Fact]
    public void EnsureScopeMatchesDifferenceType_Should_Throw_When_RealizedWithoutExplicitSettlementsScope()
    {
        var act = () => RevaluationRun.EnsureScopeMatchesDifferenceType(
            ExchangeDifferenceType.Realized, RevaluationScopeType.AllForeignCurrencyAccounts);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_SCOPE_TYPE_MISMATCH");
    }

    [Fact]
    public void EnsureScopeMatchesDifferenceType_Should_Throw_When_UnrealizedWithExplicitSettlementsScope()
    {
        var act = () => RevaluationRun.EnsureScopeMatchesDifferenceType(
            ExchangeDifferenceType.Unrealized, RevaluationScopeType.ExplicitSettlements);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_SCOPE_TYPE_MISMATCH");
    }

    [Fact]
    public void EnsureScopeMatchesDifferenceType_Should_NotThrow_ForValidCombinations()
    {
        var act1 = () => RevaluationRun.EnsureScopeMatchesDifferenceType(ExchangeDifferenceType.Realized, RevaluationScopeType.ExplicitSettlements);
        var act2 = () => RevaluationRun.EnsureScopeMatchesDifferenceType(ExchangeDifferenceType.Unrealized, RevaluationScopeType.Currency);

        act1.Should().NotThrow();
        act2.Should().NotThrow();
    }

    // ---------- Submit ----------

    [Fact]
    public void Submit_Should_TransitionDraftToPendingApproval()
    {
        var run = CreateDraft();

        run.Submit(ActorId);

        run.Status.Should().Be(RevaluationRunStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var run = CreatePendingApproval();

        var act = () => run.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }

    // ---------- Post ----------

    [Fact]
    public void Post_Should_Throw_When_NotPendingApproval()
    {
        var run = CreateDraft();

        var act = () => run.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }

    [Fact]
    public void Post_Should_Throw_When_VoucherIdEmpty()
    {
        var run = CreatePendingApproval();

        var act = () => run.Post(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REVALUATION_RUN_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Post_Should_TransitionToPosted()
    {
        var run = CreatePendingApproval();

        run.Post(Guid.NewGuid(), ActorId);

        run.Status.Should().Be(RevaluationRunStatus.Posted);
    }

    [Fact]
    public void Post_Should_Throw_When_CalledTwice_Idempotency()
    {
        var run = CreatePendingApproval();
        run.Post(Guid.NewGuid(), ActorId);

        var act = () => run.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }

    // ---------- Reject ----------

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var run = CreateDraft();

        var act = () => run.Reject("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected_And_SetReason()
    {
        var run = CreatePendingApproval();

        run.Reject("No eligible results", ActorId);

        run.Status.Should().Be(RevaluationRunStatus.Rejected);
        run.RejectionReason.Should().Be("No eligible results");
    }

    // ---------- MarkResultPosted / MarkResultFailed ----------

    [Fact]
    public void MarkResultPosted_Should_SetOutcomeVoucherId_And_IdempotencyKey()
    {
        var run = CreateDraft();
        var result = run.Results.Single();
        var voucherId = Guid.NewGuid();

        run.MarkResultPosted(result.Id, voucherId, ActorId);

        result.Outcome.Should().Be(RevaluationResultOutcome.Posted);
        result.VoucherId.Should().Be(voucherId);
        result.PostedIdempotencyKey.Should().Be(RevaluationResult.BuildIdempotencyKey(result.AccountId, result.FiscalPeriodId));
    }

    [Fact]
    public void MarkResultFailed_Should_SetOutcomeAndFailureReason()
    {
        var run = CreateDraft();
        var result = run.Results.Single();

        run.MarkResultFailed(result.Id, "Fiscal Period closed between Create and Post", ActorId);

        result.Outcome.Should().Be(RevaluationResultOutcome.Failed);
        result.FailureReason.Should().Be("Fiscal Period closed between Create and Post");
    }

    // ---------- Reverse ----------

    [Fact]
    public void Reverse_Should_Throw_When_NotPosted()
    {
        var run = CreateDraft();

        var act = () => run.Reverse(Guid.NewGuid(), "reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }

    [Fact]
    public void Reverse_Should_Throw_When_ReasonMissing()
    {
        var run = CreatePendingApproval();
        run.Post(Guid.NewGuid(), ActorId);

        var act = () => run.Reverse(Guid.NewGuid(), " ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REVALUATION_RUN_REVERSAL_REASON_REQUIRED");
    }

    [Fact]
    public void Reverse_Should_TransitionToReversed_And_ClearPostedIdempotencyKeys()
    {
        var run = CreatePendingApproval();
        var result = run.Results.Single();
        run.Post(Guid.NewGuid(), ActorId);
        run.MarkResultPosted(result.Id, run.VoucherId!.Value, ActorId);
        result.PostedIdempotencyKey.Should().NotBeNull();

        var reversalVoucherId = Guid.NewGuid();
        run.Reverse(reversalVoucherId, "Incorrect scope", ActorId);

        run.Status.Should().Be(RevaluationRunStatus.Reversed);
        run.ReversalVoucherId.Should().Be(reversalVoucherId);
        run.ReversalReason.Should().Be("Incorrect scope");
        // Business Rule 12: the history row itself is preserved verbatim - Outcome stays Posted.
        result.Outcome.Should().Be(RevaluationResultOutcome.Posted);
        result.PostedIdempotencyKey.Should().BeNull();
    }

    [Fact]
    public void Reverse_Should_Throw_When_CalledTwice()
    {
        var run = CreatePendingApproval();
        run.Post(Guid.NewGuid(), ActorId);
        run.Reverse(Guid.NewGuid(), "reason", ActorId);

        var act = () => run.Reverse(Guid.NewGuid(), "reason again", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REVALUATION_RUN_INVALID_TRANSITION");
    }
}
