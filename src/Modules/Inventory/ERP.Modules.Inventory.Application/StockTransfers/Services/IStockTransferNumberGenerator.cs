namespace ERP.Modules.Inventory.Application.StockTransfers.Services;

/// <summary>Generates the next Stock Transfer Code for a Company - "TRF-", the same in-module,
/// Serializable-isolation numbering pattern already established for StockAdjustment/CycleCountPlan.</summary>
public interface IStockTransferNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
