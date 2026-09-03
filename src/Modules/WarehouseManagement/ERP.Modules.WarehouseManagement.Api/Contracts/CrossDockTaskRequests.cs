namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreateCrossDockTaskRequest(
    Guid WarehouseId, Guid ProductId, decimal Quantity, Guid SourceBinId, Guid DestinationBinId, string? LotNumber,
    string? BatchNumber, string? SerialNumbers, string? SourceReferenceType, Guid? SourceReferenceId, string? DemandReferenceType,
    Guid? DemandReferenceId, string? Remark);

public sealed record ConfirmCrossDockSourceBinRequest(string ScannedBinCode);

public sealed record ConfirmCrossDockItemRequest(Guid ProductId, string? LotNumber, string? BatchNumber, string? SerialNumbers);

public sealed record ConfirmCrossDockDestinationBinRequest(string ScannedBinCode);
