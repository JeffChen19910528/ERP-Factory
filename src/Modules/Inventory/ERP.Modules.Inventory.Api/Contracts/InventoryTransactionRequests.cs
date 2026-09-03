namespace ERP.Modules.Inventory.Api.Contracts;

/// <summary>The production-ready Goods Receipt posting request - unlike ReceiveStockRequest, always
/// requires a traceable source document (ReferenceType/ReferenceId). See PostGoodsReceiptCommand's doc
/// comment.</summary>
public sealed record PostGoodsReceiptRequest(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, string? BatchNumber,
    DateOnly? ExpirationDate, DateOnly TransactionDate, string ReferenceType, Guid ReferenceId, string? Remark,
    IReadOnlyCollection<string>? SerialNumbers = null, decimal? UnitCost = null);

/// <summary>The production-ready Goods Issue posting request, activated for Purchase Return's own "Return
/// shall create Inventory Issue transactions" requirement. See PostGoodsIssueCommand's doc comment.</summary>
public sealed record PostGoodsIssueRequest(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, DateOnly TransactionDate,
    string ReferenceType, Guid ReferenceId, string? Remark, string? BatchNumber = null,
    IReadOnlyCollection<string>? SerialNumbers = null);
