namespace ERP.Modules.Inventory.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Inventory Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class InventoryPermissions
{
    public const string InventoryBatchCreate = "Inventory.Batch.Create";
    public const string InventoryBatchManageStatus = "Inventory.Batch.ManageStatus";
    public const string InventoryBatchRead = "Inventory.Batch.Read";
    public const string InventoryBatchUpdate = "Inventory.Batch.Update";
    public const string InventoryCostingAdjust = "Inventory.Costing.Adjust";
    public const string InventoryCostingCreate = "Inventory.Costing.Create";
    public const string InventoryCostingRead = "Inventory.Costing.Read";
    public const string InventoryCostingRecalculate = "Inventory.Costing.Recalculate";
    public const string InventoryCostingUpdate = "Inventory.Costing.Update";
    public const string InventoryCycleCountCancel = "Inventory.CycleCount.Cancel";
    public const string InventoryCycleCountComplete = "Inventory.CycleCount.Complete";
    public const string InventoryCycleCountCreate = "Inventory.CycleCount.Create";
    public const string InventoryCycleCountRead = "Inventory.CycleCount.Read";
    public const string InventoryCycleCountSubmit = "Inventory.CycleCount.Submit";
    public const string InventoryLotCreate = "Inventory.Lot.Create";
    public const string InventoryLotManageStatus = "Inventory.Lot.ManageStatus";
    public const string InventoryLotRead = "Inventory.Lot.Read";
    public const string InventoryLotUpdate = "Inventory.Lot.Update";
    public const string InventorySerialCreate = "Inventory.Serial.Create";
    public const string InventorySerialManageStatus = "Inventory.Serial.ManageStatus";
    public const string InventorySerialRead = "Inventory.Serial.Read";
    public const string InventorySerialUpdate = "Inventory.Serial.Update";
    public const string InventoryStockAdjustmentCancel = "Inventory.StockAdjustment.Cancel";
    public const string InventoryStockAdjustmentComplete = "Inventory.StockAdjustment.Complete";
    public const string InventoryStockAdjustmentCreate = "Inventory.StockAdjustment.Create";
    public const string InventoryStockAdjustmentRead = "Inventory.StockAdjustment.Read";
    public const string InventoryStockAdjustmentSubmit = "Inventory.StockAdjustment.Submit";
    public const string InventoryStockTransferCancel = "Inventory.StockTransfer.Cancel";
    public const string InventoryStockTransferComplete = "Inventory.StockTransfer.Complete";
    public const string InventoryStockTransferCreate = "Inventory.StockTransfer.Create";
    public const string InventoryStockTransferRead = "Inventory.StockTransfer.Read";
    public const string InventoryStockTransferSubmit = "Inventory.StockTransfer.Submit";
    public const string InventoryTransactionCreate = "Inventory.Transaction.Create";
    public const string InventoryTransactionRead = "Inventory.Transaction.Read";
    public const string SalesInventoryOverride = "Sales.Inventory.Override";
    public const string SalesInventoryRead = "Sales.Inventory.Read";
    public const string SalesInventoryRelease = "Sales.Inventory.Release";
    public const string SalesInventoryReserve = "Sales.Inventory.Reserve";
}
