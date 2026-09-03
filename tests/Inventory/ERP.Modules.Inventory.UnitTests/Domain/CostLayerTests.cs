using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class CostLayerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ReferenceId = Guid.NewGuid();

    private static CostLayerAggregate CreateLayer(decimal quantity = 100m, decimal unitCost = 10m) =>
        CostLayerAggregate.Create(
            TenantId, CompanyId, ProductId, WarehouseId, "LOT-1", quantity, unitCost, new DateOnly(2026, 1, 1),
            "Inventory.Receipt", ReferenceId, ActorId);

    [Fact]
    public void Create_Should_SetRemainingQuantity_EqualToQuantity()
    {
        var layer = CreateLayer(100m, 10m);

        layer.Quantity.Should().Be(100m);
        layer.RemainingQuantity.Should().Be(100m);
        layer.UnitCost.Should().Be(10m);
    }

    [Fact]
    public void Create_Should_Throw_When_QuantityNotPositive() =>
        FluentActions.Invoking(() => CreateLayer(0m))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_LAYER_QUANTITY_INVALID");

    [Fact]
    public void Create_Should_Throw_When_UnitCostNegative() =>
        FluentActions.Invoking(() => CreateLayer(unitCost: -1m))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_LAYER_UNIT_COST_INVALID");

    [Fact]
    public void Consume_Should_DecrementRemainingQuantity()
    {
        var layer = CreateLayer(100m);

        layer.Consume(40m, ActorId);

        layer.RemainingQuantity.Should().Be(60m);
        layer.Quantity.Should().Be(100m);
    }

    [Fact]
    public void Consume_Should_Throw_When_QuantityNotPositive()
    {
        var layer = CreateLayer(100m);

        FluentActions.Invoking(() => layer.Consume(0m, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_LAYER_CONSUME_QUANTITY_INVALID");
    }

    [Fact]
    public void Consume_Should_Throw_When_ExceedsRemaining()
    {
        var layer = CreateLayer(100m);

        FluentActions.Invoking(() => layer.Consume(101m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("COST_LAYER_INSUFFICIENT_REMAINING");
    }

    [Fact]
    public void Consume_Should_AllowFullyDrainingLayer()
    {
        var layer = CreateLayer(100m);

        layer.Consume(100m, ActorId);

        layer.RemainingQuantity.Should().Be(0m);
    }

    [Fact]
    public void Create_Should_Succeed_WithCurrencyId()
    {
        var currencyId = Guid.NewGuid();

        var layer = CostLayerAggregate.Create(
            TenantId, CompanyId, ProductId, WarehouseId, "LOT-1", 100m, 10m, new DateOnly(2026, 1, 1),
            "Inventory.Receipt", ReferenceId, ActorId, currencyId);

        layer.CurrencyId.Should().Be(currencyId);
    }

    [Fact]
    public void Create_Should_HaveNullCurrencyId_When_Omitted() =>
        CreateLayer().CurrencyId.Should().BeNull();
}
