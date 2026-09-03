using ERP.Modules.Sales.Domain.Promotions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class PromotionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveFrom = new(2026, 1, 1);

    private static PromotionAggregate CreatePercentage(decimal discountValue = 10m, int priority = 10, string code = "SUMMER10") =>
        PromotionAggregate.Create(
            TenantId, CompanyId, code, "Summer Sale 10%", PromotionType.Percentage, discountValue, null, null,
            EffectiveFrom, null, priority, null, null, null, null, ActorId);

    private static PromotionAggregate CreateFixedAmount(decimal discountValue = 5m, string code = "FIVEOFF") =>
        PromotionAggregate.Create(
            TenantId, CompanyId, code, "Five Off", PromotionType.FixedAmount, discountValue, null, null,
            EffectiveFrom, null, 10, null, null, null, null, ActorId);

    private static PromotionAggregate CreateBuyXGetY(int buy = 3, int get = 1, string code = "BUY3GET1") =>
        PromotionAggregate.Create(
            TenantId, CompanyId, code, "Buy 3 Get 1 Free", PromotionType.BuyXGetY, null, buy, get,
            EffectiveFrom, null, 10, null, null, null, null, ActorId);

    [Fact]
    public void Create_Should_CreateDraftPromotion_WithPercentage()
    {
        var promotion = CreatePercentage();

        promotion.Status.Should().Be(PromotionStatus.Draft);
        promotion.PromotionType.Should().Be(PromotionType.Percentage);
        promotion.DiscountValue.Should().Be(10m);
        promotion.Version.Should().Be(1);
        promotion.DomainEvents.Should().Contain(e => e.GetType().Name == "PromotionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_PercentageMissingDiscountValue()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.Percentage, null, null, null, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_DISCOUNT_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_PercentageOutOfRange()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.Percentage, 150m, null, null, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_DISCOUNT_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_PercentageAlsoSpecifiesBuyGet()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.Percentage, 10m, 3, 1, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_BUY_GET_NOT_ALLOWED");
    }

    [Fact]
    public void Create_Should_CreateDraftPromotion_WithFixedAmount()
    {
        var promotion = CreateFixedAmount();

        promotion.PromotionType.Should().Be(PromotionType.FixedAmount);
        promotion.DiscountValue.Should().Be(5m);
    }

    [Fact]
    public void Create_Should_Throw_When_FixedAmountNotPositive()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.FixedAmount, 0m, null, null, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_DISCOUNT_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_CreateDraftPromotion_WithBuyXGetY()
    {
        var promotion = CreateBuyXGetY();

        promotion.PromotionType.Should().Be(PromotionType.BuyXGetY);
        promotion.BuyQuantity.Should().Be(3);
        promotion.GetQuantity.Should().Be(1);
        promotion.DiscountValue.Should().BeNull();
    }

    [Fact]
    public void Create_Should_Throw_When_BuyXGetY_MissingQuantities()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.BuyXGetY, null, null, 1, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_BUY_GET_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_BuyXGetY_AlsoSpecifiesDiscountValue()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.BuyXGetY, 10m, 3, 1, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_DISCOUNT_VALUE_NOT_ALLOWED");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeEmpty()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "  ", "X", PromotionType.Percentage, 10m, null, null, EffectiveFrom, null, 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_EffectiveRangeInvalid()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.Percentage, 10m, null, null,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), 10, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_EFFECTIVE_RANGE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_PriorityNegative()
    {
        var act = () => PromotionAggregate.Create(
            TenantId, CompanyId, "X", "X", PromotionType.Percentage, 10m, null, null, EffectiveFrom, null, -1, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PROMOTION_PRIORITY_INVALID");
    }

    [Fact]
    public void Create_Should_RoundTrip_CustomerAndProductEligibility()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var promotion = PromotionAggregate.Create(
            TenantId, CompanyId, "SCOPED", "Scoped Promotion", PromotionType.Percentage, 10m, null, null, EffectiveFrom, null, 10,
            [customerId], "VIP", [productId], "Electronics", ActorId);

        promotion.CustomerIds.Should().ContainSingle(id => id == customerId);
        promotion.CustomerCategory.Should().Be("VIP");
        promotion.ProductIds.Should().ContainSingle(id => id == productId);
        promotion.ProductCategory.Should().Be("Electronics");
    }

    [Fact]
    public void Update_Should_Succeed_WhenDraft()
    {
        var promotion = CreatePercentage();

        promotion.Update("New Name", PromotionType.Percentage, 20m, null, null, EffectiveFrom, null, 5, null, null, null, null, ActorId);

        promotion.Name.Should().Be("New Name");
        promotion.DiscountValue.Should().Be(20m);
        promotion.Priority.Should().Be(5);
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var promotion = CreatePercentage();
        promotion.Activate(ActorId);

        var act = () => promotion.Update("New Name", PromotionType.Percentage, 20m, null, null, EffectiveFrom, null, 5, null, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_NOT_DRAFT");
    }

    [Fact]
    public void Activate_Should_Succeed_FromDraft()
    {
        var promotion = CreatePercentage();

        promotion.Activate(ActorId);

        promotion.Status.Should().Be(PromotionStatus.Active);
        promotion.DomainEvents.Should().Contain(e => e.GetType().Name == "PromotionActivated");
    }

    [Fact]
    public void Activate_Should_Throw_When_AlreadyActive()
    {
        var promotion = CreatePercentage();
        promotion.Activate(ActorId);

        var act = () => promotion.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachRuleDefinition_Should_Throw_When_NotActive()
    {
        var promotion = CreatePercentage();

        var act = () => promotion.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Deactivate_Should_Succeed_WhenActive()
    {
        var promotion = CreatePercentage();
        promotion.Activate(ActorId);

        promotion.Deactivate(ActorId);

        promotion.Status.Should().Be(PromotionStatus.Inactive);
    }

    [Fact]
    public void Expire_Should_Succeed_FromActiveOrInactive()
    {
        var active = CreatePercentage(code: "A");
        active.Activate(ActorId);
        active.Expire(ActorId);
        active.Status.Should().Be(PromotionStatus.Expired);

        var inactive = CreatePercentage(code: "B");
        inactive.Activate(ActorId);
        inactive.Deactivate(ActorId);
        inactive.Expire(ActorId);
        inactive.Status.Should().Be(PromotionStatus.Expired);
    }

    [Fact]
    public void Expire_Should_Throw_When_Draft()
    {
        var promotion = CreatePercentage();

        var act = () => promotion.Expire(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Succeed_WhenInactiveOrExpired()
    {
        var inactive = CreatePercentage(code: "A");
        inactive.Activate(ActorId);
        inactive.Deactivate(ActorId);
        inactive.Archive(ActorId);
        inactive.Status.Should().Be(PromotionStatus.Archived);
        inactive.IsDeleted.Should().BeTrue();

        var expired = CreatePercentage(code: "B");
        expired.Activate(ActorId);
        expired.Expire(ActorId);
        expired.Archive(ActorId);
        expired.Status.Should().Be(PromotionStatus.Archived);
    }

    [Fact]
    public void Archive_Should_Throw_When_Active()
    {
        var promotion = CreatePercentage();
        promotion.Activate(ActorId);

        var act = () => promotion.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateNewVersion_Should_ProduceDraftCopy_WithIncrementedVersion()
    {
        var promotion = CreatePercentage(code: "VERSIONED");
        promotion.Activate(ActorId);
        promotion.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        var newVersion = promotion.CreateNewVersion(ActorId);

        newVersion.Code.Should().Be(promotion.Code);
        newVersion.Version.Should().Be(2);
        newVersion.Status.Should().Be(PromotionStatus.Draft);
        newVersion.PreviousVersionId.Should().Be(promotion.Id);
        newVersion.RuleDefinitionId.Should().BeNull();
        promotion.DomainEvents.Should().Contain(e => e.GetType().Name == "PromotionNewVersionCreated");
    }

    [Fact]
    public void CreateNewVersion_Should_Throw_WhenDraft()
    {
        var promotion = CreatePercentage();

        var act = () => promotion.CreateNewVersion(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PROMOTION_INVALID_TRANSITION");
    }

    [Fact]
    public void IsUsable_Should_BeTrue_When_ActiveAndWithinRange()
    {
        var promotion = CreatePercentage();
        promotion.Activate(ActorId);

        promotion.IsUsable(EffectiveFrom).Should().BeTrue();
        promotion.IsUsable(EffectiveFrom.AddDays(-1)).Should().BeFalse();
    }
}
