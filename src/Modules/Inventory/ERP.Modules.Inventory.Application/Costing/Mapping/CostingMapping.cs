using ERP.Modules.Inventory.Application.Costing.Dtos;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.Application.Costing.Mapping;

public static class CostingMapping
{
    public static CostingPolicyDto ToDto(this CostingPolicyAggregate policy) => new(
        policy.Id,
        policy.ProductId,
        policy.WarehouseId,
        policy.Method.ToString(),
        policy.StandardCost,
        policy.CurrencyId,
        policy.LastRecalculatedOnHandQuantity,
        policy.LastRecalculatedAverageCost,
        policy.LastRecalculatedTotalValue,
        policy.LastRecalculatedAt);

    public static CostLayerDto ToDto(this CostLayerAggregate layer) => new(
        layer.Id,
        layer.ProductId,
        layer.WarehouseId,
        layer.LotNumber,
        layer.Quantity,
        layer.RemainingQuantity,
        layer.UnitCost,
        layer.CurrencyId,
        layer.ReceivedDate,
        layer.ReferenceType,
        layer.ReferenceId);

    public static CostAdjustmentDto ToDto(this CostAdjustmentAggregate adjustment) => new(
        adjustment.Id,
        adjustment.ProductId,
        adjustment.WarehouseId,
        adjustment.Amount,
        adjustment.CurrencyId,
        adjustment.Reason,
        adjustment.AdjustedAt);
}
