using ERP.Modules.Inventory.Domain.Reservations.Services;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.Application.Reservations.Services;

/// <summary>
/// For each request line, loads candidate StockItem lots at the line's (or the reservation's default)
/// warehouse, orders them via IStockAllocationStrategy (FIFO/FEFO), and greedily allocates from each
/// lot in order until the line's requested quantity is satisfied or stock runs out - "Support Full
/// Reservation, Partial Reservation". Each StockItem.Reserve() call enforces its own
/// AvailableQuantity invariant, so overselling is structurally impossible even under this greedy
/// allocation.
/// </summary>
public sealed class ReservationAllocationService(IStockItemRepository stockItemRepository, IStockAllocationStrategy allocationStrategy)
    : IReservationAllocationService
{
    public async Task AllocateAsync(InventoryReservationEntity reservation, Guid actorId, CancellationToken cancellationToken = default)
    {
        foreach (var line in reservation.RequestLines.ToList())
        {
            var remaining = line.RemainingQuantity;
            if (remaining <= 0)
            {
                continue;
            }

            var warehouseId = line.RequestedWarehouseId ?? reservation.WarehouseId;
            var candidates = await stockItemRepository.GetAvailableAsync(reservation.CompanyId, line.ProductId, warehouseId, cancellationToken);
            var ordered = allocationStrategy.OrderForAllocation(candidates);

            foreach (var stockItem in ordered)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var take = Math.Min(remaining, stockItem.AvailableQuantity);
                if (take <= 0)
                {
                    continue;
                }

                stockItem.Reserve(take, actorId);
                stockItemRepository.Update(stockItem);
                reservation.RecordAllocation(line.LineNumber, warehouseId, stockItem.Id, stockItem.LotNumber, stockItem.BatchNumber, take, null, actorId);
                remaining -= take;
            }
        }

        reservation.CompleteAllocationPass(actorId);
    }
}
