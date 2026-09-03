using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;

namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreateBinRequest(
    Guid WarehouseId, string Code, string ZoneCode, string AisleCode, string RackCode, string ShelfCode,
    BinType BinType, decimal? CapacityMaxQuantity, string? CapacityUnitOfMeasure, string? Remark);

public sealed record UpdateBinRequest(BinType BinType, decimal? CapacityMaxQuantity, string? CapacityUnitOfMeasure, string? Remark);
