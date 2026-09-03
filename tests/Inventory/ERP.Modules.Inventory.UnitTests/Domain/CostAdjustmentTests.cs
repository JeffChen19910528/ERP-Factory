using ERP.Modules.Inventory.Domain.Costing.Events;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class CostAdjustmentTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static CostAdjustmentAggregate CreateAdjustment(decimal amount = 100m, string reason = "Physical damage write-down") =>
        CostAdjustmentAggregate.Create(TenantId, CompanyId, ProductId, WarehouseId, amount, reason, DateTimeOffset.UtcNow, ActorId);

    [Fact]
    public void Create_Should_Succeed()
    {
        var adjustment = CreateAdjustment(-50m, "Damage");

        adjustment.Amount.Should().Be(-50m);
        adjustment.Reason.Should().Be("Damage");
        adjustment.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "InventoryCostAdjusted");
    }

    [Fact]
    public void Create_Should_Throw_When_ProductMissing() =>
        FluentActions.Invoking(() => CostAdjustmentAggregate.Create(TenantId, CompanyId, Guid.Empty, WarehouseId, 10m, "reason", DateTimeOffset.UtcNow, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_ADJUSTMENT_PRODUCT_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_WarehouseMissing() =>
        FluentActions.Invoking(() => CostAdjustmentAggregate.Create(TenantId, CompanyId, ProductId, Guid.Empty, 10m, "reason", DateTimeOffset.UtcNow, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_ADJUSTMENT_WAREHOUSE_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_AmountIsZero() =>
        FluentActions.Invoking(() => CreateAdjustment(0m))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_ADJUSTMENT_AMOUNT_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_ReasonMissing() =>
        FluentActions.Invoking(() => CreateAdjustment(reason: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COST_ADJUSTMENT_REASON_REQUIRED");

    [Fact]
    public void Create_Should_Succeed_WithCurrencyId()
    {
        var currencyId = Guid.NewGuid();

        var adjustment = CostAdjustmentAggregate.Create(
            TenantId, CompanyId, ProductId, WarehouseId, -50m, "Damage", DateTimeOffset.UtcNow, ActorId, currencyId);

        adjustment.CurrencyId.Should().Be(currencyId);
    }

    [Fact]
    public void Create_Should_HaveNullCurrencyId_When_Omitted() =>
        CreateAdjustment().CurrencyId.Should().BeNull();

    [Fact]
    public void Create_Should_RaiseInventoryCostAdjusted_WithFullPayload_ForFinanceReadiness()
    {
        var currencyId = Guid.NewGuid();
        var adjustedAt = DateTimeOffset.UtcNow;

        var adjustment = CostAdjustmentAggregate.Create(
            TenantId, CompanyId, ProductId, WarehouseId, -50m, "Damage", adjustedAt, ActorId, currencyId);

        var payload = (InventoryCostAdjusted)adjustment.DomainEvents.Single(e => e.GetType().Name == "InventoryCostAdjusted");

        payload.CostAdjustmentId.Should().Be(adjustment.Id);
        payload.TenantId.Should().Be(TenantId);
        payload.CompanyId.Should().Be(CompanyId);
        payload.ProductId.Should().Be(ProductId);
        payload.WarehouseId.Should().Be(WarehouseId);
        payload.Amount.Should().Be(-50m);
        payload.CurrencyId.Should().Be(currencyId);
        payload.Reason.Should().Be("Damage");
        payload.AdjustedAt.Should().Be(adjustedAt);
    }
}
