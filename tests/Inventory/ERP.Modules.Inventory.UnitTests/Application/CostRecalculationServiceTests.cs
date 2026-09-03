using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Domain.Transactions;
using FluentAssertions;
using InventoryTransactionAggregate = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;

namespace ERP.Modules.Inventory.UnitTests.Application;

/// <summary>
/// CostRecalculationService is a pure function with no I/O - these tests exercise it directly against
/// hand-built InventoryTransaction snapshots, without any repository or database, proving the FIFO/Average
/// replay math and - critically - that recalculating twice against unchanged history always yields identical
/// results (see docs/specifications/usecases/inventory/InventoryCosting.md's reproducibility requirement).
/// </summary>
public class CostRecalculationServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ReferenceId = Guid.NewGuid();

    private static InventoryTransactionAggregate Receipt(decimal quantity, decimal unitCost, DateOnly date) =>
        InventoryTransactionAggregate.CreateReceipt(
            TenantId, CompanyId, ProductId, WarehouseId, quantity, null, null, null, date,
            "Purchase.GoodsReceipt", ReferenceId, null, Guid.NewGuid(), unitCost: unitCost);

    private static InventoryTransactionAggregate Issue(decimal quantity, DateOnly date) =>
        InventoryTransactionAggregate.CreateIssue(
            TenantId, CompanyId, ProductId, WarehouseId, quantity, null, null, date,
            "Sales.ShipmentLine", ReferenceId, null, Guid.NewGuid());

    [Fact]
    public void Fifo_Should_ConsumeOldestLayerFirst()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 5m, new DateOnly(2026, 1, 1)),
            Receipt(10m, 8m, new DateOnly(2026, 1, 5)),
            Issue(15m, new DateOnly(2026, 1, 10)),
        };

        var result = CostRecalculationService.Recalculate(CostingMethod.Fifo, transactions);

        result.OnHandQuantity.Should().Be(5m);
        result.Layers.Should().ContainSingle();
        result.Layers[0].UnitCost.Should().Be(8m);
        result.Layers[0].RemainingQuantity.Should().Be(5m);
        result.TotalValue.Should().Be(40m);
        result.AverageCost.Should().Be(8m);
    }

    [Fact]
    public void Fifo_Should_DropFullyConsumedLayers()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 5m, new DateOnly(2026, 1, 1)),
            Issue(10m, new DateOnly(2026, 1, 2)),
        };

        var result = CostRecalculationService.Recalculate(CostingMethod.Fifo, transactions);

        result.OnHandQuantity.Should().Be(0m);
        result.Layers.Should().BeEmpty();
        result.TotalValue.Should().Be(0m);
    }

    [Fact]
    public void Fifo_Should_ConsumeAcrossMultipleLayers()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(5m, 2m, new DateOnly(2026, 1, 1)),
            Receipt(5m, 4m, new DateOnly(2026, 1, 2)),
            Receipt(5m, 6m, new DateOnly(2026, 1, 3)),
            Issue(8m, new DateOnly(2026, 1, 4)),
        };

        var result = CostRecalculationService.Recalculate(CostingMethod.Fifo, transactions);

        result.OnHandQuantity.Should().Be(7m);
        result.Layers.Should().HaveCount(2);
        result.Layers[0].UnitCost.Should().Be(4m);
        result.Layers[0].RemainingQuantity.Should().Be(2m);
        result.Layers[1].UnitCost.Should().Be(6m);
        result.Layers[1].RemainingQuantity.Should().Be(5m);
        result.TotalValue.Should().Be(2m * 4m + 5m * 6m);
    }

    [Fact]
    public void Average_Should_ComputeMovingAverage_AcrossReceipts()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 4m, new DateOnly(2026, 1, 1)),
            Receipt(10m, 6m, new DateOnly(2026, 1, 2)),
        };

        var result = CostRecalculationService.Recalculate(CostingMethod.Average, transactions);

        result.OnHandQuantity.Should().Be(20m);
        result.TotalValue.Should().Be(100m);
        result.AverageCost.Should().Be(5m);
        result.Layers.Should().BeEmpty();
    }

    [Fact]
    public void Average_Should_ConsumeAtCurrentAverageCost_OnIssue()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 4m, new DateOnly(2026, 1, 1)),
            Receipt(10m, 6m, new DateOnly(2026, 1, 2)),
            Issue(5m, new DateOnly(2026, 1, 3)),
        };

        var result = CostRecalculationService.Recalculate(CostingMethod.Average, transactions);

        result.OnHandQuantity.Should().Be(15m);
        result.AverageCost.Should().Be(5m);
        result.TotalValue.Should().Be(75m);
    }

    [Fact]
    public void Recalculate_Should_BeIdempotent_When_ReplayedTwice_Fifo()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 5m, new DateOnly(2026, 1, 1)),
            Receipt(10m, 8m, new DateOnly(2026, 1, 5)),
            Issue(15m, new DateOnly(2026, 1, 10)),
            Receipt(5m, 9m, new DateOnly(2026, 1, 15)),
            Issue(3m, new DateOnly(2026, 1, 20)),
        };

        var first = CostRecalculationService.Recalculate(CostingMethod.Fifo, transactions);
        var second = CostRecalculationService.Recalculate(CostingMethod.Fifo, transactions);

        second.OnHandQuantity.Should().Be(first.OnHandQuantity);
        second.TotalValue.Should().Be(first.TotalValue);
        second.AverageCost.Should().Be(first.AverageCost);
        second.Layers.Should().BeEquivalentTo(first.Layers);
    }

    [Fact]
    public void Recalculate_Should_BeIdempotent_When_ReplayedTwice_Average()
    {
        var transactions = new List<InventoryTransactionAggregate>
        {
            Receipt(10m, 5m, new DateOnly(2026, 1, 1)),
            Receipt(10m, 8m, new DateOnly(2026, 1, 5)),
            Issue(15m, new DateOnly(2026, 1, 10)),
        };

        var first = CostRecalculationService.Recalculate(CostingMethod.Average, transactions);
        var second = CostRecalculationService.Recalculate(CostingMethod.Average, transactions);

        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public void Recalculate_Should_Throw_For_StandardMethod() =>
        FluentActions.Invoking(() => CostRecalculationService.Recalculate(CostingMethod.Standard, []))
            .Should().Throw<ArgumentOutOfRangeException>();
}
