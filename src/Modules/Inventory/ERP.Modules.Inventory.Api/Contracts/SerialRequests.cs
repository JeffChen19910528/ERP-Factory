namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateSerialRequest(Guid ProductId, string SerialNumber, Guid? LotId, Guid? BatchId, string? Remark);

public sealed record UpdateSerialDetailsRequest(Guid? LotId, Guid? BatchId, string? Remark);
