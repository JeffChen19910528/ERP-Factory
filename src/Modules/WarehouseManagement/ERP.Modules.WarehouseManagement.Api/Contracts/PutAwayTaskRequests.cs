using PutAwayStrategy = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayStrategy;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;

namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreatePutAwayTaskRequest(
    Guid WarehouseId, Guid ProductId, decimal Quantity, string? LotNumber, string? BatchNumber, string? SerialNumbers,
    PutAwayStrategy Strategy, Guid? ExplicitBinId, string? ZoneCode, WarehouseTaskPriority Priority, string? SourceReferenceType,
    Guid? SourceReferenceId, string? Remark);

public sealed record ConfirmPutAwayBinRequest(string ScannedBinCode);

public sealed record ConfirmPutAwayItemRequest(string? LotNumber, string? BatchNumber, string? SerialNumbers);
