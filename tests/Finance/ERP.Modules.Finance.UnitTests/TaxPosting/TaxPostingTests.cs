using ERP.Modules.Finance.Domain.TaxPosting;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using TaxPostingAggregate = ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;

namespace ERP.Modules.Finance.UnitTests.TaxPosting;

/// <summary>Domain aggregate unit tests for <see cref="TaxPostingAggregate"/> - mirrors RevaluationRunTests'
/// own pattern (Create/Post/Skip/Reverse transition guards and error codes).</summary>
public class TaxPostingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TaxProfileId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid TaxAccountId = Guid.NewGuid();
    private static readonly Guid SourceReferenceId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 3, 15);

    private static TaxPostingAggregate CreateDraft(
        decimal taxAmount = 72m, Guid? taxAccountId = null, TaxDirection direction = TaxDirection.Input) =>
        TaxPostingAggregate.Create(
            TenantId, CompanyId, "TXP-2026-000001", direction, TaxPostingSourceTypes.SupplierInvoice, SourceReferenceId, TaxProfileId, 10m,
            720m, taxAmount, CurrencyId, FiscalPeriodId, PostingDate, taxAccountId ?? TaxAccountId, null, null, "Input Tax", ActorId);

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Throw_When_PostingNumberMissing()
    {
        var act = () => TaxPostingAggregate.Create(
            TenantId, CompanyId, " ", TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, SourceReferenceId, TaxProfileId, 10m, 720m,
            72m, CurrencyId, FiscalPeriodId, PostingDate, TaxAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_SourceReferenceMissing()
    {
        var act = () => TaxPostingAggregate.Create(
            TenantId, CompanyId, "TXP-2026-000001", TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.Empty, TaxProfileId, 10m,
            720m, 72m, CurrencyId, FiscalPeriodId, PostingDate, TaxAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_SOURCE_REFERENCE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodMissing()
    {
        var act = () => TaxPostingAggregate.Create(
            TenantId, CompanyId, "TXP-2026-000001", TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, SourceReferenceId, TaxProfileId,
            10m, 720m, 72m, CurrencyId, Guid.Empty, PostingDate, TaxAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_TaxAmountPositive_And_TaxAccountEmpty()
    {
        var act = () => TaxPostingAggregate.Create(
            TenantId, CompanyId, "TXP-2026-000001", TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, SourceReferenceId, TaxProfileId,
            10m, 720m, 72m, CurrencyId, FiscalPeriodId, PostingDate, Guid.Empty, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_TAX_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AdjustmentWithoutOriginalReference()
    {
        var act = () => TaxPostingAggregate.Create(
            TenantId, CompanyId, "TXP-2026-000002", TaxDirection.Input, TaxPostingSourceTypes.TaxAdjustment, Guid.NewGuid(), TaxProfileId,
            10m, 50m, 50m, CurrencyId, FiscalPeriodId, PostingDate, TaxAccountId, null, "Correction", null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_ADJUSTMENT_REFERENCE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus()
    {
        var posting = CreateDraft();

        posting.Status.Should().Be(TaxPostingStatus.Draft);
        posting.TaxAmount.Should().Be(72m);
        posting.PostedIdempotencyKey.Should().BeNull();
    }

    // ---------- Post ----------

    [Fact]
    public void Post_Should_TransitionToPosted_And_SetIdempotencyKey()
    {
        var posting = CreateDraft();
        var voucherId = Guid.NewGuid();

        posting.Post(voucherId, ActorId);

        posting.Status.Should().Be(TaxPostingStatus.Posted);
        posting.VoucherId.Should().Be(voucherId);
        posting.PostedIdempotencyKey.Should().Be(TaxPostingAggregate.BuildIdempotencyKey(TaxPostingSourceTypes.SupplierInvoice, SourceReferenceId));
    }

    [Fact]
    public void Post_Should_Throw_When_VoucherIdEmpty()
    {
        var posting = CreateDraft();

        var act = () => posting.Post(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Post_Should_Throw_When_CalledTwice_Idempotency()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);

        var act = () => posting.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_INVALID_TRANSITION");
    }

    // ---------- Skip ----------

    [Fact]
    public void Skip_Should_TransitionToSkipped_And_SetReason()
    {
        var posting = CreateDraft(taxAmount: 0m, taxAccountId: Guid.Empty);

        posting.Skip("Exempt", ActorId);

        posting.Status.Should().Be(TaxPostingStatus.Skipped);
        posting.SkipReason.Should().Be("Exempt");
    }

    [Fact]
    public void Skip_Should_Throw_When_ReasonMissing()
    {
        var posting = CreateDraft(taxAmount: 0m, taxAccountId: Guid.Empty);

        var act = () => posting.Skip(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_POSTING_SKIP_REASON_REQUIRED");
    }

    [Fact]
    public void Skip_Should_Throw_When_NotDraft()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);

        var act = () => posting.Skip("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_INVALID_TRANSITION");
    }

    // ---------- Reverse ----------

    [Fact]
    public void Reverse_Should_Throw_When_NotPosted()
    {
        var posting = CreateDraft();

        var act = () => posting.Reverse(Guid.NewGuid(), "reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_INVALID_TRANSITION");
    }

    [Fact]
    public void Reverse_Should_TransitionToReversed_And_ClearIdempotencyKey()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);
        var reversalVoucherId = Guid.NewGuid();

        posting.Reverse(reversalVoucherId, "Incorrect tax profile", ActorId);

        posting.Status.Should().Be(TaxPostingStatus.Reversed);
        posting.ReversalVoucherId.Should().Be(reversalVoucherId);
        posting.PostedIdempotencyKey.Should().BeNull();
        // The history row itself is preserved verbatim - the original computed amounts stay untouched.
        posting.TaxAmount.Should().Be(72m);
    }

    [Fact]
    public void Reverse_Should_Throw_When_AlreadySettled()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);
        posting.AssignToSettlement(Guid.NewGuid(), ActorId);

        var act = () => posting.Reverse(Guid.NewGuid(), "reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_ALREADY_SETTLED");
    }

    // ---------- AssignToSettlement / ClearSettlement ----------

    [Fact]
    public void AssignToSettlement_Should_Throw_When_NotPosted()
    {
        var posting = CreateDraft();

        var act = () => posting.AssignToSettlement(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_INVALID_TRANSITION");
    }

    [Fact]
    public void AssignToSettlement_Should_Throw_When_AlreadyAssigned()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);
        posting.AssignToSettlement(Guid.NewGuid(), ActorId);

        var act = () => posting.AssignToSettlement(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_POSTING_ALREADY_SETTLED");
    }

    [Fact]
    public void ClearSettlement_Should_ReleaseClaim()
    {
        var posting = CreateDraft();
        posting.Post(Guid.NewGuid(), ActorId);
        posting.AssignToSettlement(Guid.NewGuid(), ActorId);

        posting.ClearSettlement(ActorId);

        posting.TaxSettlementId.Should().BeNull();
    }
}
