namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateBatchRequest(
    Guid ProductId, string BatchNumber, Guid? LotId, DateOnly? ManufacturingDate, DateOnly? ExpirationDate,
    string? SupplierBatchNumber, string? Remark);

public sealed record UpdateBatchDetailsRequest(
    Guid? LotId, DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierBatchNumber, string? Remark);
