using ERP.Modules.Finance.Domain.TaxPosting;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using TaxSettlementAggregate = ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.UnitTests.TaxPosting;

public class TaxSettlementTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid TaxProfileId = Guid.NewGuid();
    private static readonly Guid ClearingAccountId = Guid.NewGuid();
    private static readonly DateOnly SettlementDate = new(2026, 3, 31);

    private static TaxSettlementAggregate CreateDraft(decimal totalInput = 200m, decimal totalOutput = 500m) =>
        TaxSettlementAggregate.Create(
            TenantId, CompanyId, "TXS-2026-000001", FiscalPeriodId, TaxProfileId, SettlementDate, totalInput, totalOutput, ClearingAccountId,
            [Guid.NewGuid(), Guid.NewGuid()], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoIncludedPostings()
    {
        var act = () => TaxSettlementAggregate.Create(
            TenantId, CompanyId, "TXS-2026-000001", FiscalPeriodId, TaxProfileId, SettlementDate, 0m, 0m, ClearingAccountId, [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_SETTLEMENT_NO_POSTINGS");
    }

    [Fact]
    public void Create_Should_ComputeNetAmount_AsOutputMinusInput()
    {
        var settlement = CreateDraft(totalInput: 200m, totalOutput: 500m);

        settlement.NetAmount.Should().Be(300m);
        settlement.Status.Should().Be(TaxSettlementStatus.Draft);
        settlement.IncludedTaxPostingIds.Should().HaveCount(2);
    }

    [Fact]
    public void Create_Should_ComputeNegativeNetAmount_When_InputExceedsOutput()
    {
        var settlement = CreateDraft(totalInput: 800m, totalOutput: 500m);

        settlement.NetAmount.Should().Be(-300m);
    }

    [Fact]
    public void Settle_Should_TransitionToSettled()
    {
        var settlement = CreateDraft();
        var voucherId = Guid.NewGuid();

        settlement.Settle(voucherId, ActorId);

        settlement.Status.Should().Be(TaxSettlementStatus.Settled);
        settlement.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Settle_Should_Throw_When_CalledTwice()
    {
        var settlement = CreateDraft();
        settlement.Settle(Guid.NewGuid(), ActorId);

        var act = () => settlement.Settle(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_SETTLEMENT_INVALID_TRANSITION");
    }

    [Fact]
    public void Reverse_Should_Throw_When_NotSettled()
    {
        var settlement = CreateDraft();

        var act = () => settlement.Reverse(Guid.NewGuid(), "reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_SETTLEMENT_INVALID_TRANSITION");
    }

    [Fact]
    public void Reverse_Should_TransitionToReversed()
    {
        var settlement = CreateDraft();
        settlement.Settle(Guid.NewGuid(), ActorId);
        var reversalVoucherId = Guid.NewGuid();

        settlement.Reverse(reversalVoucherId, "Wrong period", ActorId);

        settlement.Status.Should().Be(TaxSettlementStatus.Reversed);
        settlement.ReversalVoucherId.Should().Be(reversalVoucherId);
        settlement.ReversalReason.Should().Be("Wrong period");
    }
}
