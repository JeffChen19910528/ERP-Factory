using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Domain.Costing.Events;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class CostingPolicyTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static CostingPolicyAggregate CreatePolicy(CostingMethod method = CostingMethod.Fifo, decimal? standardCost = null) =>
        CostingPolicyAggregate.Create(TenantId, CompanyId, ProductId, WarehouseId, method, standardCost, ActorId);

    [Fact]
    public void Create_Should_Succeed_ForFifo()
    {
        var policy = CreatePolicy();

        policy.Method.Should().Be(CostingMethod.Fifo);
        policy.StandardCost.Should().BeNull();
        policy.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CostingPolicyCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_ProductMissing() =>
        FluentActions.Invoking(() => CostingPolicyAggregate.Create(TenantId, CompanyId, Guid.Empty, WarehouseId, CostingMethod.Fifo, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_PRODUCT_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_WarehouseMissing() =>
        FluentActions.Invoking(() => CostingPolicyAggregate.Create(TenantId, CompanyId, ProductId, Guid.Empty, CostingMethod.Fifo, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_WAREHOUSE_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_StandardMethod_WithoutStandardCost() =>
        FluentActions.Invoking(() => CreatePolicy(CostingMethod.Standard))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_STANDARD_COST_REQUIRED");

    [Fact]
    public void Create_Should_Succeed_ForStandard_WithStandardCost()
    {
        var policy = CreatePolicy(CostingMethod.Standard, 12.5m);

        policy.Method.Should().Be(CostingMethod.Standard);
        policy.StandardCost.Should().Be(12.5m);
    }

    [Fact]
    public void ChangeMethod_Should_ClearStandardCost_When_SwitchingAwayFromStandard()
    {
        var policy = CreatePolicy(CostingMethod.Standard, 12.5m);

        policy.ChangeMethod(CostingMethod.Fifo, null, ActorId);

        policy.Method.Should().Be(CostingMethod.Fifo);
        policy.StandardCost.Should().BeNull();
        policy.DomainEvents.Should().Contain(e => e.GetType().Name == "CostingPolicyMethodChanged");
    }

    [Fact]
    public void ChangeMethod_Should_Throw_When_SwitchingToStandard_WithoutStandardCost()
    {
        var policy = CreatePolicy();

        FluentActions.Invoking(() => policy.ChangeMethod(CostingMethod.Standard, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_STANDARD_COST_REQUIRED");
    }

    [Fact]
    public void UpdateStandardCost_Should_Throw_When_MethodIsNotStandard()
    {
        var policy = CreatePolicy();

        FluentActions.Invoking(() => policy.UpdateStandardCost(5m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_NOT_STANDARD_METHOD");
    }

    [Fact]
    public void UpdateStandardCost_Should_Throw_When_Negative()
    {
        var policy = CreatePolicy(CostingMethod.Standard, 10m);

        FluentActions.Invoking(() => policy.UpdateStandardCost(-1m, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("COSTING_POLICY_STANDARD_COST_INVALID");
    }

    [Fact]
    public void UpdateStandardCost_Should_Succeed_When_MethodIsStandard()
    {
        var policy = CreatePolicy(CostingMethod.Standard, 10m);

        policy.UpdateStandardCost(15m, ActorId);

        policy.StandardCost.Should().Be(15m);
    }

    [Fact]
    public void ApplyRecalculationSnapshot_Should_SetSnapshotFields()
    {
        var policy = CreatePolicy();
        var now = DateTimeOffset.UtcNow;

        policy.ApplyRecalculationSnapshot(100m, 5m, 500m, now, ActorId);

        policy.LastRecalculatedOnHandQuantity.Should().Be(100m);
        policy.LastRecalculatedAverageCost.Should().Be(5m);
        policy.LastRecalculatedTotalValue.Should().Be(500m);
        policy.LastRecalculatedAt.Should().Be(now);
        policy.DomainEvents.Should().Contain(e => e.GetType().Name == "InventoryValuePosted");
    }

    [Fact]
    public void Create_Should_Succeed_WithCurrencyId()
    {
        var currencyId = Guid.NewGuid();

        var policy = CostingPolicyAggregate.Create(TenantId, CompanyId, ProductId, WarehouseId, CostingMethod.Fifo, null, ActorId, currencyId);

        policy.CurrencyId.Should().Be(currencyId);
    }

    [Fact]
    public void Create_Should_HaveNullCurrencyId_When_Omitted() =>
        CreatePolicy().CurrencyId.Should().BeNull();

    [Fact]
    public void ApplyRecalculationSnapshot_Should_RaiseInventoryValuePosted_WithFullPayload_ForFinanceReadiness()
    {
        var currencyId = Guid.NewGuid();
        var policy = CostingPolicyAggregate.Create(TenantId, CompanyId, ProductId, WarehouseId, CostingMethod.Fifo, null, ActorId, currencyId);
        var now = DateTimeOffset.UtcNow;

        policy.ApplyRecalculationSnapshot(100m, 5m, 500m, now, ActorId);

        var raised = policy.DomainEvents.Single(e => e.GetType().Name == "InventoryValuePosted");
        var payload = (InventoryValuePosted)raised;

        payload.CostingPolicyId.Should().Be(policy.Id);
        payload.TenantId.Should().Be(TenantId);
        payload.CompanyId.Should().Be(CompanyId);
        payload.ProductId.Should().Be(ProductId);
        payload.WarehouseId.Should().Be(WarehouseId);
        payload.Method.Should().Be(CostingMethod.Fifo);
        payload.OnHandQuantity.Should().Be(100m);
        payload.AverageCost.Should().Be(5m);
        payload.TotalValue.Should().Be(500m);
        payload.CurrencyId.Should().Be(currencyId);
        payload.RecalculatedAt.Should().Be(now);
    }
}
