using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Domain.Transactions;

namespace ERP.Modules.Inventory.Application.Costing.Services;

/// <summary>One surviving Fifo layer after replay - RemainingQuantity may be less than Quantity (partially
/// consumed) but is always greater than zero (fully-consumed layers are dropped, never carried forward).</summary>
public sealed record CostLayerSnapshot(
    string? LotNumber, decimal Quantity, decimal RemainingQuantity, decimal UnitCost, DateOnly ReceivedDate,
    string ReferenceType, Guid ReferenceId);

public sealed record CostRecalculationResult(
    decimal OnHandQuantity, decimal AverageCost, decimal TotalValue, IReadOnlyList<CostLayerSnapshot> Layers);

/// <summary>
/// Pure Application-layer domain service - no I/O of its own, deterministic, idempotent. Replays an already-
/// loaded, ordered list of InventoryTransaction snapshots for one Product/Warehouse into either FIFO cost
/// layers or a single moving-average (Quantity, TotalValue) pair, per the CostingPolicy's own Method. Called
/// exclusively by RecalculateCostCommandHandler, which owns all persistence (deleting prior CostLayer rows,
/// inserting the new ones, writing the snapshot onto CostingPolicy) - this class only computes the result, it
/// never talks to a repository, which is what makes "recalculate twice against unchanged history yields
/// identical results" trivially testable in isolation (see
/// docs/specifications/usecases/inventory/InventoryCosting.md's reproducibility requirement). Standard
/// costing needs no replay at all (valuation is a live on-hand-quantity x StandardCost multiplication done at
/// query time) so it is intentionally not handled here.
/// </summary>
public static class CostRecalculationService
{
    public static CostRecalculationResult Recalculate(CostingMethod method, IReadOnlyList<InventoryTransaction> transactions) =>
        method switch
        {
            CostingMethod.Fifo => RecalculateFifo(transactions),
            CostingMethod.Average => RecalculateAverage(transactions),
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Cost Recalculation only supports Fifo and Average - Standard Cost is never replayed."),
        };

    private static CostRecalculationResult RecalculateFifo(IReadOnlyList<InventoryTransaction> transactions)
    {
        var layers = new List<MutableLayer>();

        foreach (var transaction in transactions)
        {
            if (transaction.Direction == InventoryTransactionDirection.In)
            {
                layers.Add(new MutableLayer(
                    transaction.LotNumber, transaction.Quantity, transaction.UnitCost ?? 0m, transaction.TransactionDate,
                    transaction.ReferenceType, transaction.ReferenceId));
                continue;
            }

            var remainingToConsume = transaction.Quantity;
            foreach (var layer in layers)
            {
                if (remainingToConsume <= 0)
                {
                    break;
                }

                if (layer.RemainingQuantity <= 0)
                {
                    continue;
                }

                var consumed = Math.Min(layer.RemainingQuantity, remainingToConsume);
                layer.RemainingQuantity -= consumed;
                remainingToConsume -= consumed;
            }
        }

        var survivingLayers = layers
            .Where(l => l.RemainingQuantity > 0)
            .Select(l => new CostLayerSnapshot(l.LotNumber, l.Quantity, l.RemainingQuantity, l.UnitCost, l.ReceivedDate, l.ReferenceType, l.ReferenceId))
            .ToList();

        var onHandQuantity = survivingLayers.Sum(l => l.RemainingQuantity);
        var totalValue = survivingLayers.Sum(l => l.RemainingQuantity * l.UnitCost);
        var averageCost = onHandQuantity > 0 ? totalValue / onHandQuantity : 0m;

        return new CostRecalculationResult(onHandQuantity, averageCost, totalValue, survivingLayers);
    }

    private static CostRecalculationResult RecalculateAverage(IReadOnlyList<InventoryTransaction> transactions)
    {
        var quantity = 0m;
        var totalValue = 0m;

        foreach (var transaction in transactions)
        {
            if (transaction.Direction == InventoryTransactionDirection.In)
            {
                var currentAverage = quantity > 0 ? totalValue / quantity : 0m;
                var unitCost = transaction.UnitCost ?? currentAverage;
                quantity += transaction.Quantity;
                totalValue += transaction.Quantity * unitCost;
                continue;
            }

            var averageCost = quantity > 0 ? totalValue / quantity : 0m;
            var consumed = Math.Min(transaction.Quantity, quantity);
            totalValue -= consumed * averageCost;
            quantity -= consumed;
        }

        var finalAverageCost = quantity > 0 ? totalValue / quantity : 0m;

        return new CostRecalculationResult(quantity, finalAverageCost, totalValue, []);
    }

    private sealed class MutableLayer(
        string? lotNumber, decimal quantity, decimal unitCost, DateOnly receivedDate, string referenceType, Guid referenceId)
    {
        public string? LotNumber { get; } = lotNumber;

        public decimal Quantity { get; } = quantity;

        public decimal RemainingQuantity { get; set; } = quantity;

        public decimal UnitCost { get; } = unitCost;

        public DateOnly ReceivedDate { get; } = receivedDate;

        public string ReferenceType { get; } = referenceType;

        public Guid ReferenceId { get; } = referenceId;
    }
}
