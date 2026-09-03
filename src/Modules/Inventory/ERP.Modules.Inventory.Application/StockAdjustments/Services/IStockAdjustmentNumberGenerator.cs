namespace ERP.Modules.Inventory.Application.StockAdjustments.Services;

/// <summary>Generates the next Stock Adjustment Code for a Company - "ADJ-", the same in-module,
/// Serializable-isolation numbering pattern already established for CycleCountPlan/every Purchase document
/// (no shared Document Number module exists yet; flagged as the same carried-forward duplication technical
/// debt).</summary>
public interface IStockAdjustmentNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
