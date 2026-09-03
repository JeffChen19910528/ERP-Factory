using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CreateStockAdjustment;

namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateStockAdjustmentRequest(
    string Reason, string? ReferenceDocumentType, Guid? ReferenceDocumentId, string? Remark,
    IReadOnlyCollection<CreateStockAdjustmentLineInput> Lines);
