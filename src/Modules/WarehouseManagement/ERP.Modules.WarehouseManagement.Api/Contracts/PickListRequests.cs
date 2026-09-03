using PickingStrategy = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickingStrategy;

namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreatePickListRequest(Guid ShipmentId, PickingStrategy Strategy, string? ZoneCode, string? Remark);

public sealed record ConfirmPickListLineRequest(
    string? ScannedBinCode, Guid? ScannedProductId, decimal? Quantity, string? LotNumber, string? BatchNumber, string? SerialNumbers);

public sealed record ShortPickPickListLineRequest(string ShortPickReason);

public sealed record ReportPickExceptionRequest(string ExceptionReason);
