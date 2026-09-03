using ERP.Modules.Inventory.Application.StockTransfers.Commands.CreateStockTransfer;

namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateStockTransferRequest(
    Guid SourceWarehouseId, Guid DestinationWarehouseId, string TransferReason, DateOnly TransferDate, string? Remark,
    IReadOnlyCollection<CreateStockTransferLineInput> Lines);
