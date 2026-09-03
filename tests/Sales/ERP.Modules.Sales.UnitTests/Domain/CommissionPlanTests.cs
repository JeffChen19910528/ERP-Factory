using ERP.Modules.Sales.Domain.CommissionPlans;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class CommissionPlanTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveFrom = new(2026, 1, 1);

    private static readonly CommissionRateTier[] TwoTiers =
    [
        new(0m, 10000m, 2m),
        new(10000m, null, 3m)
    ];

    private static CommissionPlanAggregate Create(
        string code = "STANDARD", Guid? salespersonId = null, string? salespersonCategory = null,
        IReadOnlyCollection<CommissionRateTier>? tiers = null, int priority = 10) =>
        CommissionPlanAggregate.Create(
            TenantId, CompanyId, code, "Standard Plan", salespersonId, salespersonCategory, EffectiveFrom, null,
            priority, tiers ?? TwoTiers, ActorId);

    [Fact]
    public void Create_Should_CreateDraftPlan_WithTiers()
    {
        var plan = Create();

        plan.Status.Should().Be(CommissionPlanStatus.Draft);
        plan.Version.Should().Be(1);
        plan.Tiers.Should().HaveCount(2);
        plan.Tiers.First().RatePercentage.Should().Be(2m);
        plan.DomainEvents.Should().Contain(e => e.GetType().Name == "CommissionPlanCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeEmpty()
    {
        var act = () => CommissionPlanAggregate.Create(
            TenantId, CompanyId, "  ", "X", null, null, EffectiveFrom, null, 10, TwoTiers, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_NoTiers()
    {
        var act = () => CommissionPlanAggregate.Create(
            TenantId, CompanyId, "X", "X", null, null, EffectiveFrom, null, 10, [], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_TIERS_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_TiersHaveGap()
    {
        CommissionRateTier[] tiersWithGap = [new(0m, 5000m, 2m), new(6000m, null, 3m)];

        var act = () => Create(tiers: tiersWithGap);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_TIERS_NOT_CONTIGUOUS");
    }

    [Fact]
    public void Create_Should_Throw_When_NonLastTierIsOpenEnded()
    {
        CommissionRateTier[] badTiers = [new(0m, null, 2m), new(10000m, null, 3m)];

        var act = () => Create(tiers: badTiers);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_TIER_RANGE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_RateOutOfRange()
    {
        CommissionRateTier[] badTiers = [new(0m, null, 0m)];

        var act = () => Create(tiers: badTiers);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_TIER_RATE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_SalespersonIdAndCategoryBothSet()
    {
        var act = () => CommissionPlanAggregate.Create(
            TenantId, CompanyId, "X", "X", Guid.NewGuid(), "SeniorRep", EffectiveFrom, null, 10, TwoTiers, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_ELIGIBILITY_CONFLICT");
    }

    [Fact]
    public void Update_Should_Succeed_WhenDraft()
    {
        var plan = Create();
        CommissionRateTier[] newTiers = [new(0m, null, 5m)];

        plan.Update("New Name", null, null, EffectiveFrom, null, 20, newTiers, ActorId);

        plan.Name.Should().Be("New Name");
        plan.Priority.Should().Be(20);
        plan.Tiers.Should().ContainSingle(t => t.RatePercentage == 5m);
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var plan = Create();
        plan.Activate(ActorId);

        var act = () => plan.Update("New Name", null, null, EffectiveFrom, null, 20, TwoTiers, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_NOT_DRAFT");
    }

    [Fact]
    public void Activate_Should_Succeed_FromDraft()
    {
        var plan = Create();

        plan.Activate(ActorId);

        plan.Status.Should().Be(CommissionPlanStatus.Active);
        plan.DomainEvents.Should().Contain(e => e.GetType().Name == "CommissionPlanActivated");
    }

    [Fact]
    public void Deactivate_Should_Succeed_WhenActive()
    {
        var plan = Create();
        plan.Activate(ActorId);

        plan.Deactivate(ActorId);

        plan.Status.Should().Be(CommissionPlanStatus.Inactive);
    }

    [Fact]
    public void Expire_Should_Succeed_FromActiveOrInactive()
    {
        var plan = Create();
        plan.Activate(ActorId);
        plan.Expire(ActorId);

        plan.Status.Should().Be(CommissionPlanStatus.Expired);
    }

    [Fact]
    public void Archive_Should_Succeed_WhenInactiveOrExpired()
    {
        var plan = Create();
        plan.Activate(ActorId);
        plan.Deactivate(ActorId);
        plan.Archive(ActorId);

        plan.Status.Should().Be(CommissionPlanStatus.Archived);
        plan.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Throw_When_Active()
    {
        var plan = Create();
        plan.Activate(ActorId);

        var act = () => plan.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateNewVersion_Should_ProduceDraftCopy_WithIncrementedVersion()
    {
        var plan = Create(code: "VERSIONED");
        plan.Activate(ActorId);
        plan.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        var newVersion = plan.CreateNewVersion(ActorId);

        newVersion.Code.Should().Be(plan.Code);
        newVersion.Version.Should().Be(2);
        newVersion.Status.Should().Be(CommissionPlanStatus.Draft);
        newVersion.PreviousVersionId.Should().Be(plan.Id);
        newVersion.RuleDefinitionId.Should().BeNull();
        newVersion.Tiers.Should().HaveCount(2);
        plan.DomainEvents.Should().Contain(e => e.GetType().Name == "CommissionPlanNewVersionCreated");
    }

    [Fact]
    public void CreateNewVersion_Should_Throw_WhenDraft()
    {
        var plan = Create();

        var act = () => plan.CreateNewVersion(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_PLAN_INVALID_TRANSITION");
    }

    [Fact]
    public void IsUsable_Should_BeTrue_When_ActiveAndWithinRange()
    {
        var plan = Create();
        plan.Activate(ActorId);

        plan.IsUsable(EffectiveFrom).Should().BeTrue();
        plan.IsUsable(EffectiveFrom.AddDays(-1)).Should().BeFalse();
    }
}
