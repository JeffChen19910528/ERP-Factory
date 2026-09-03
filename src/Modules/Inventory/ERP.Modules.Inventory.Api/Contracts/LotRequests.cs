namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateLotRequest(
    Guid ProductId, string LotNumber, DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierLotNumber,
    string? Remark);

public sealed record UpdateLotDetailsRequest(DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierLotNumber, string? Remark);
