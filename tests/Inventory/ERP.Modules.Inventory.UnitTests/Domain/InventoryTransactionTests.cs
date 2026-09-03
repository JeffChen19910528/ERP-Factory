using ERP.Modules.Inventory.Domain.Transactions;
using ERP.Modules.Inventory.Domain.Transactions.Events;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using InventoryTransactionAggregate = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class InventoryTransactionTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ReferenceId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private static InventoryTransactionAggregate CreateReceipt(decimal quantity = 10m, string referenceType = "Purchase.GoodsReceipt") =>
        InventoryTransactionAggregate.CreateReceipt(
            TenantId, CompanyId, ProductId, WarehouseId, quantity, "LOT-1", "BATCH-1", null, TransactionDate,
            referenceType, ReferenceId, "remark", ActorId);

    [Fact]
    public void CreateReceipt_Should_SetTypeAndDirection()
    {
        var transaction = CreateReceipt(10m);

        transaction.TransactionType.Should().Be(InventoryTransactionType.Receipt);
        transaction.Direction.Should().Be(InventoryTransactionDirection.In);
        transaction.Quantity.Should().Be(10m);
        transaction.ReferenceType.Should().Be("Purchase.GoodsReceipt");
        transaction.ReferenceId.Should().Be(ReferenceId);
        transaction.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "InventoryTransactionPosted");
    }

    [Fact]
    public void CreateReceipt_Should_Throw_When_QuantityIsNotPositive() =>
        FluentActions.Invoking(() => CreateReceipt(0m))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVENTORY_TRANSACTION_QUANTITY_INVALID");

    [Fact]
    public void CreateReceipt_Should_Throw_When_ReferenceTypeMissing() =>
        FluentActions.Invoking(() => CreateReceipt(referenceType: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVENTORY_TRANSACTION_REFERENCE_TYPE_REQUIRED");

    [Fact]
    public void CreateReceipt_Should_Throw_When_ReferenceIdEmpty() =>
        FluentActions.Invoking(() => InventoryTransactionAggregate.CreateReceipt(
                TenantId, CompanyId, ProductId, WarehouseId, 10m, null, null, null, TransactionDate,
                "Purchase.GoodsReceipt", Guid.Empty, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVENTORY_TRANSACTION_REFERENCE_ID_REQUIRED");

    [Fact]
    public void CreateIssue_Should_SetTypeAndDirection()
    {
        var transaction = InventoryTransactionAggregate.CreateIssue(
            TenantId, CompanyId, ProductId, WarehouseId, 4m, "LOT-1", null, TransactionDate,
            "Purchase.PurchaseReturnLine", ReferenceId, "remark", ActorId);

        transaction.TransactionType.Should().Be(InventoryTransactionType.Issue);
        transaction.Direction.Should().Be(InventoryTransactionDirection.Out);
        transaction.Quantity.Should().Be(4m);
        transaction.ReferenceType.Should().Be("Purchase.PurchaseReturnLine");
        transaction.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "InventoryTransactionPosted");
    }

    [Fact]
    public void CreateIssue_Should_Throw_When_QuantityIsNotPositive() =>
        FluentActions.Invoking(() => InventoryTransactionAggregate.CreateIssue(
                TenantId, CompanyId, ProductId, WarehouseId, 0m, "LOT-1", null, TransactionDate,
                "Purchase.PurchaseReturnLine", ReferenceId, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVENTORY_TRANSACTION_QUANTITY_INVALID");

    [Theory]
    [InlineData(InventoryTransactionDirection.In)]
    [InlineData(InventoryTransactionDirection.Out)]
    public void CreateAdjustment_Should_SetTypeAndCallerSuppliedDirection(InventoryTransactionDirection direction)
    {
        var transaction = InventoryTransactionAggregate.CreateAdjustment(
            TenantId, CompanyId, ProductId, WarehouseId, 5m, "LOT-1", "BATCH-1", direction, TransactionDate,
            "Inventory.CycleCountTask", ReferenceId, "remark", ActorId);

        transaction.TransactionType.Should().Be(InventoryTransactionType.Adjustment);
        transaction.Direction.Should().Be(direction);
        transaction.Quantity.Should().Be(5m);
        transaction.BatchNumber.Should().Be("BATCH-1");
        transaction.ReferenceType.Should().Be("Inventory.CycleCountTask");
        transaction.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "InventoryTransactionPosted");
    }

    [Fact]
    public void CreateAdjustment_Should_Throw_When_QuantityIsNotPositive() =>
        FluentActions.Invoking(() => InventoryTransactionAggregate.CreateAdjustment(
                TenantId, CompanyId, ProductId, WarehouseId, 0m, "LOT-1", null, InventoryTransactionDirection.In, TransactionDate,
                "Inventory.CycleCountTask", ReferenceId, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVENTORY_TRANSACTION_QUANTITY_INVALID");

    [Fact]
    public void CreateReceipt_Should_StoreSerialNumbers_When_Supplied()
    {
        var transaction = InventoryTransactionAggregate.CreateReceipt(
            TenantId, CompanyId, ProductId, WarehouseId, 2m, "LOT-1", "BATCH-1", null, TransactionDate,
            "Purchase.GoodsReceipt", ReferenceId, null, ActorId, ["SN-1", "SN-2"]);

        transaction.SerialNumbers.Should().BeEquivalentTo(["SN-1", "SN-2"]);
    }

    [Fact]
    public void CreateReceipt_Should_HaveEmptySerialNumbers_When_Omitted() =>
        CreateReceipt().SerialNumbers.Should().BeEmpty();

    [Fact]
    public void CreateIssue_Should_StoreSerialNumbers_When_Supplied()
    {
        var transaction = InventoryTransactionAggregate.CreateIssue(
            TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-1", null, TransactionDate,
            "Inventory.StockTransferLine", ReferenceId, null, ActorId, serialNumbers: ["SN-1"]);

        transaction.SerialNumbers.Should().BeEquivalentTo(["SN-1"]);
    }

    [Fact]
    public void CreateAdjustment_Should_StoreSerialNumbers_When_Supplied()
    {
        var transaction = InventoryTransactionAggregate.CreateAdjustment(
            TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-1", null, InventoryTransactionDirection.In, TransactionDate,
            "Inventory.CycleCountTask", ReferenceId, null, ActorId, serialNumbers: ["SN-1"]);

        transaction.SerialNumbers.Should().BeEquivalentTo(["SN-1"]);
    }

    [Fact]
    public void CreateReceipt_Should_StoreUnitCost_When_Supplied()
    {
        var transaction = InventoryTransactionAggregate.CreateReceipt(
            TenantId, CompanyId, ProductId, WarehouseId, 2m, "LOT-1", "BATCH-1", null, TransactionDate,
            "Purchase.GoodsReceipt", ReferenceId, null, ActorId, unitCost: 9.99m);

        transaction.UnitCost.Should().Be(9.99m);
    }

    [Fact]
    public void CreateReceipt_Should_HaveNullUnitCost_When_Omitted() =>
        CreateReceipt().UnitCost.Should().BeNull();

    [Fact]
    public void CreateIssue_Should_AlwaysHaveNullUnitCost()
    {
        var transaction = InventoryTransactionAggregate.CreateIssue(
            TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-1", null, TransactionDate,
            "Inventory.StockTransferLine", ReferenceId, null, ActorId);

        transaction.UnitCost.Should().BeNull();
    }

    [Fact]
    public void CreateAdjustment_Should_StoreUnitCost_When_Supplied()
    {
        var transaction = InventoryTransactionAggregate.CreateAdjustment(
            TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-1", null, InventoryTransactionDirection.In, TransactionDate,
            "Inventory.CycleCountTask", ReferenceId, null, ActorId, unitCost: 4.5m);

        transaction.UnitCost.Should().Be(4.5m);
    }

    [Fact]
    public void CreateReceipt_Should_CarryUnitCost_OnInventoryTransactionPostedEvent_ForFinanceReadiness()
    {
        var transaction = InventoryTransactionAggregate.CreateReceipt(
            TenantId, CompanyId, ProductId, WarehouseId, 2m, "LOT-1", "BATCH-1", null, TransactionDate,
            "Purchase.GoodsReceipt", ReferenceId, null, ActorId, unitCost: 9.99m);

        var payload = (InventoryTransactionPosted)transaction.DomainEvents.Single(e => e.GetType().Name == "InventoryTransactionPosted");

        payload.UnitCost.Should().Be(9.99m);
    }

    [Fact]
    public void CreateIssue_Should_HaveNullUnitCost_OnInventoryTransactionPostedEvent()
    {
        var transaction = InventoryTransactionAggregate.CreateIssue(
            TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-1", null, TransactionDate,
            "Inventory.StockTransferLine", ReferenceId, null, ActorId);

        var payload = (InventoryTransactionPosted)transaction.DomainEvents.Single(e => e.GetType().Name == "InventoryTransactionPosted");

        payload.UnitCost.Should().BeNull();
    }
}
