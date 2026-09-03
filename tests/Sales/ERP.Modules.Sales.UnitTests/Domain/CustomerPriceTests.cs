using ERP.Modules.Sales.Domain.CustomerPrices;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using CustomerPriceAggregate = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class CustomerPriceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly DateOnly EffectiveFrom = new(2026, 1, 1);

    private static CustomerPriceAggregate CreateFixedPrice(decimal unitPrice = 90m, int priority = 10, int minQuantity = 0) =>
        CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, unitPrice, null,
            minQuantity, EffectiveFrom, null, priority, ActorId);

    private static CustomerPriceAggregate CreateDiscount(decimal discountPercentage = 15m, int priority = 10) =>
        CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.DiscountPercentage, null, discountPercentage,
            0, EffectiveFrom, null, priority, ActorId);

    [Fact]
    public void Create_Should_CreateDraftCustomerPrice_WithFixedPrice()
    {
        var customerPrice = CreateFixedPrice();

        customerPrice.Status.Should().Be(CustomerPriceStatus.Draft);
        customerPrice.PricingType.Should().Be(CustomerPricingType.FixedPrice);
        customerPrice.UnitPrice.Should().Be(90m);
        customerPrice.DiscountPercentage.Should().BeNull();
        customerPrice.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CustomerPriceCreated");
    }

    [Fact]
    public void Create_Should_CreateDraftCustomerPrice_WithDiscountPercentage()
    {
        var customerPrice = CreateDiscount();

        customerPrice.PricingType.Should().Be(CustomerPricingType.DiscountPercentage);
        customerPrice.DiscountPercentage!.Value.Should().Be(15m);
        customerPrice.UnitPrice.Should().BeNull();
    }

    [Fact]
    public void Create_Should_Throw_When_FixedPrice_Missing_UnitPrice()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, null, null, 0, EffectiveFrom, null, 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_UNIT_PRICE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FixedPrice_AlsoSpecifiesDiscount()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, 90m, 10m, 0, EffectiveFrom, null, 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_DISCOUNT_NOT_ALLOWED");
    }

    [Fact]
    public void Create_Should_Throw_When_DiscountType_Missing_Discount()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.DiscountPercentage, null, null, 0, EffectiveFrom, null, 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_DISCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_EffectiveRangeInvalid()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, 90m, null, 0,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_EFFECTIVE_RANGE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_PriorityNegative()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, 90m, null, 0, EffectiveFrom, null, -1, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_PRIORITY_INVALID");
    }

    [Fact]
    public void Update_Should_Succeed_WhenDraft()
    {
        var customerPrice = CreateFixedPrice();

        customerPrice.Update(CustomerPricingType.FixedPrice, 80m, null, 5, EffectiveFrom, null, 20, ActorId);

        customerPrice.UnitPrice.Should().Be(80m);
        customerPrice.Priority.Should().Be(20);
        customerPrice.MinQuantity.Should().Be(5);
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);

        var act = () => customerPrice.Update(CustomerPricingType.FixedPrice, 80m, null, 0, EffectiveFrom, null, 20, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_NOT_DRAFT");
    }

    [Fact]
    public void Create_Should_Throw_When_CurrencyEmpty()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, Guid.Empty, CustomerPricingType.FixedPrice, 90m, null, 0, EffectiveFrom, null, 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_CURRENCY_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_MinQuantityNegative()
    {
        var act = () => CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, 90m, null, -1, EffectiveFrom, null, 10, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_MIN_QUANTITY_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_With_MinQuantityTier_And_CurrencyId()
    {
        var customerPrice = CreateFixedPrice(minQuantity: 10);

        customerPrice.MinQuantity.Should().Be(10);
        customerPrice.CurrencyId.Should().Be(CurrencyId);
    }

    [Fact]
    public void Update_Should_Throw_When_MinQuantityNegative()
    {
        var customerPrice = CreateFixedPrice();

        var act = () => customerPrice.Update(CustomerPricingType.FixedPrice, 80m, null, -1, EffectiveFrom, null, 20, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_MIN_QUANTITY_INVALID");
    }

    [Fact]
    public void Activate_Should_Succeed_FromDraft()
    {
        var customerPrice = CreateFixedPrice();

        customerPrice.Activate(ActorId);

        customerPrice.Status.Should().Be(CustomerPriceStatus.Active);
        customerPrice.DomainEvents.Should().Contain(e => e.GetType().Name == "CustomerPriceActivated");
    }

    [Fact]
    public void Activate_Should_Throw_When_AlreadyActive()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);

        var act = () => customerPrice.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachRuleDefinition_Should_Succeed_WhenActive()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);
        var ruleDefinitionId = Guid.NewGuid();

        customerPrice.AttachRuleDefinition(ruleDefinitionId, ActorId);

        customerPrice.RuleDefinitionId.Should().Be(ruleDefinitionId);
    }

    [Fact]
    public void AttachRuleDefinition_Should_Throw_When_NotActive()
    {
        var customerPrice = CreateFixedPrice();

        var act = () => customerPrice.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Deactivate_Should_Succeed_WhenActive()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);

        customerPrice.Deactivate(ActorId);

        customerPrice.Status.Should().Be(CustomerPriceStatus.Inactive);
    }

    [Fact]
    public void Deactivate_Should_Throw_When_Draft()
    {
        var customerPrice = CreateFixedPrice();

        var act = () => customerPrice.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Succeed_WhenInactive()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);
        customerPrice.Deactivate(ActorId);

        customerPrice.Archive(ActorId);

        customerPrice.Status.Should().Be(CustomerPriceStatus.Archived);
        customerPrice.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Throw_When_Active()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);

        var act = () => customerPrice.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_PRICE_INVALID_TRANSITION");
    }

    [Fact]
    public void IsUsable_Should_BeFalse_When_NotActive()
    {
        var customerPrice = CreateFixedPrice();

        customerPrice.IsUsable(EffectiveFrom).Should().BeFalse();
    }

    [Fact]
    public void IsUsable_Should_BeTrue_When_ActiveAndWithinRange()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);

        customerPrice.IsUsable(EffectiveFrom).Should().BeTrue();
        customerPrice.IsUsable(EffectiveFrom.AddDays(-1)).Should().BeFalse();
    }

    [Fact]
    public void FullLifecycle_ReActivation_Should_NotRequireNewRuleDefinition()
    {
        var customerPrice = CreateFixedPrice();
        customerPrice.Activate(ActorId);
        var ruleDefinitionId = Guid.NewGuid();
        customerPrice.AttachRuleDefinition(ruleDefinitionId, ActorId);
        customerPrice.Deactivate(ActorId);

        customerPrice.Activate(ActorId);

        customerPrice.Status.Should().Be(CustomerPriceStatus.Active);
        customerPrice.RuleDefinitionId.Should().Be(ruleDefinitionId);
    }
}
