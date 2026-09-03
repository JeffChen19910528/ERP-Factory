using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using BinAggregate = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Mapping;

public static class BinMapping
{
    public static BinDto ToDto(this BinAggregate bin) => new(
        bin.Id,
        bin.WarehouseId,
        bin.Code,
        bin.ZoneCode,
        bin.AisleCode,
        bin.RackCode,
        bin.ShelfCode,
        bin.BinType.ToString(),
        bin.Status.ToString(),
        bin.CapacityMaxQuantity,
        bin.CapacityUnitOfMeasure,
        bin.Remark,
        bin.IsAvailable);
}
