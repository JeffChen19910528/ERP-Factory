using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Domain.Transactions;

namespace ERP.Modules.Inventory.Application.Costing.Services;

/// <summary>
/// Inventory Value History - a pure read-time replay projection over InventoryTransaction history, never a
/// persisted ledger of its own (mirrors Lot/Batch/Serial's own History queries, which never independently
/// store what the Stock Ledger already implies - see
/// docs/specifications/usecases/inventory/InventoryCosting.md's "Inventory Value History" rule). Traces the
/// running on-hand quantity and total value after every transaction, using the same replay logic as
/// CostRecalculationService (kept as a separate, simpler pure function here since it must report an
/// intermediate snapshot per step, not only the final state).
/// </summary>
public static class InventoryValueHistoryProjector
{
    public static IReadOnlyList<InventoryValueHistoryEntryDto> Project(
        CostingMethod method, decimal? standardCost, IReadOnlyList<InventoryTransaction> transactions) =>
        method switch
        {
            CostingMethod.Standard => ProjectStandard(standardCost, transactions),
            CostingMethod.Average => ProjectAverage(transactions),
            CostingMethod.Fifo => ProjectFifo(transactions),
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unsupported Costing Method."),
        };

    private static IReadOnlyList<InventoryValueHistoryEntryDto> ProjectStandard(decimal? standardCost, IReadOnlyList<InventoryTransaction> transactions)
    {
        var cost = standardCost ?? 0m;
        var onHand = 0m;
        var entries = new List<InventoryValueHistoryEntryDto>(transactions.Count);

        foreach (var transaction in transactions)
        {
            onHand += transaction.Direction == InventoryTransactionDirection.In ? transaction.Quantity : -transaction.Quantity;
            entries.Add(new InventoryValueHistoryEntryDto(
                transaction.TransactionDate, transaction.TransactionType.ToString(), transaction.Direction.ToString(),
                transaction.Quantity, transaction.UnitCost, onHand, onHand * cost));
        }

        return entries;
    }

    private static IReadOnlyList<InventoryValueHistoryEntryDto> ProjectAverage(IReadOnlyList<InventoryTransaction> transactions)
    {
        var quantity = 0m;
        var totalValue = 0m;
        var entries = new List<InventoryValueHistoryEntryDto>(transactions.Count);

        foreach (var transaction in transactions)
        {
            if (transaction.Direction == InventoryTransactionDirection.In)
            {
                var currentAverage = quantity > 0 ? totalValue / quantity : 0m;
                var unitCost = transaction.UnitCost ?? currentAverage;
                quantity += transaction.Quantity;
                totalValue += transaction.Quantity * unitCost;
            }
            else
            {
                var averageCost = quantity > 0 ? totalValue / quantity : 0m;
                var consumed = Math.Min(transaction.Quantity, quantity);
                totalValue -= consumed * averageCost;
                quantity -= consumed;
            }

            entries.Add(new InventoryValueHistoryEntryDto(
                transaction.TransactionDate, transaction.TransactionType.ToString(), transaction.Direction.ToString(),
                transaction.Quantity, transaction.UnitCost, quantity, totalValue));
        }

        return entries;
    }

    private static IReadOnlyList<InventoryValueHistoryEntryDto> ProjectFifo(IReadOnlyList<InventoryTransaction> transactions)
    {
        var layers = new List<(decimal Quantity, decimal UnitCost)>();
        var entries = new List<InventoryValueHistoryEntryDto>(transactions.Count);

        foreach (var transaction in transactions)
        {
            if (transaction.Direction == InventoryTransactionDirection.In)
            {
                layers.Add((transaction.Quantity, transaction.UnitCost ?? 0m));
            }
            else
            {
                var remainingToConsume = transaction.Quantity;
                for (var i = 0; i < layers.Count && remainingToConsume > 0; i++)
                {
                    var (layerQuantity, layerUnitCost) = layers[i];
                    if (layerQuantity <= 0)
                    {
                        continue;
                    }

                    var consumed = Math.Min(layerQuantity, remainingToConsume);
                    layers[i] = (layerQuantity - consumed, layerUnitCost);
                    remainingToConsume -= consumed;
                }
            }

            var onHand = layers.Sum(l => l.Quantity);
            var totalValue = layers.Sum(l => l.Quantity * l.UnitCost);

            entries.Add(new InventoryValueHistoryEntryDto(
                transaction.TransactionDate, transaction.TransactionType.ToString(), transaction.Direction.ToString(),
                transaction.Quantity, transaction.UnitCost, onHand, totalValue));
        }

        return entries;
    }
}
