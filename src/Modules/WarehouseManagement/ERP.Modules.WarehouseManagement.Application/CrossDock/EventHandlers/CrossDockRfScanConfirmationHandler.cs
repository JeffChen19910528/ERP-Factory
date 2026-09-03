using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockDestinationBin;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockItem;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockSourceBin;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.EventHandlers;

/// <summary>
/// Subscribes to RF Device Foundation's shared RfScanCommandDispatched notification (Business Rule 11,
/// docs/specifications/usecases/warehouse/CrossDock.md) - the only reference in this entire feature to
/// anything RF-Device-related, and it is a BuildingBlocks-hosted type, never a project reference to
/// ERP.Modules.RfDevice.*. Filters by TargetEntityType, resolves the CrossDockTask by TargetEntityId, infers
/// scan role from ParsedFields' own shape (a GTIN key means an Item/GS1 scan; a Value key means a Bin scan).
/// Since a Bin scan alone cannot say which of the two Bins (Source or Destination) was scanned, this handler
/// is the one genuinely new piece of scan-routing logic Cross Dock adds: it resolves the scanned Bin's own
/// Code to a Bin Id and compares it against the Task's own recorded SourceBinId/DestinationBinId, dispatching
/// to whichever matches. An unmatched Bin scan is treated as a Source-Bin-confirmation attempt by convention,
/// so it still surfaces the correct CROSS_DOCK_SOURCE_BIN_MISMATCH Exception rather than being silently
/// dropped (Edge Cases).
/// </summary>
public sealed class CrossDockRfScanConfirmationHandler(ISender sender, ICrossDockTaskRepository crossDockTaskRepository,
    IWarehouseTaskRepository warehouseTaskRepository, IBinRepository binRepository) : INotificationHandler<RfScanCommandDispatched>
{
    private const string TargetEntityType = "WarehouseManagement.CrossDockTask";

    public async Task Handle(RfScanCommandDispatched notification, CancellationToken cancellationToken)
    {
        if (notification.TargetEntityType != TargetEntityType || !notification.TargetEntityId.HasValue)
        {
            return;
        }

        var crossDockTaskId = notification.TargetEntityId.Value;

        if (notification.ParsedFields.TryGetValue("GTIN", out var gtin))
        {
            notification.ParsedFields.TryGetValue("BatchOrLot", out var batchOrLot);
            notification.ParsedFields.TryGetValue("SerialNumber", out var serialNumber);

            var crossDockTaskForItem = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId, cancellationToken);
            if (crossDockTaskForItem is null)
            {
                return;
            }

            var warehouseTaskForItem = await warehouseTaskRepository.GetByIdAsync(crossDockTaskForItem.WarehouseTaskId, cancellationToken);
            if (warehouseTaskForItem is null)
            {
                return;
            }

            // GS1's own AI 10 ("BatchOrLot") is a single field - it does not distinguish Lot from Batch the
            // way this platform's WarehouseTask does (mirrors PutAwayRfScanConfirmationHandler's identical
            // reasoning). The Task's own ProductId is not carried by a Bin/Item scan's GTIN directly this
            // sprint - the linked WarehouseTask's own ProductId is used, since a scan targeting this specific
            // Task is inherently for that Task's own Product.
            await sender.Send(
                new ConfirmCrossDockItemCommand(crossDockTaskId, warehouseTaskForItem.ProductId, batchOrLot, batchOrLot, serialNumber),
                cancellationToken);
            return;
        }

        if (!notification.ParsedFields.TryGetValue("Value", out var scannedBinCode))
        {
            return;
        }

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId, cancellationToken);
        if (crossDockTask is null)
        {
            return;
        }

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(crossDockTask.WarehouseTaskId, cancellationToken);
        if (warehouseTask is null)
        {
            return;
        }

        var scannedBin = await binRepository.GetByCodeAsync(warehouseTask.WarehouseId, scannedBinCode, cancellationToken);

        // An unmatched Bin scan (Code not found, or found but neither Bin) is routed to Confirm Source Bin
        // by convention (Business Rule 11/Edge Cases) - it still surfaces a visible CROSS_DOCK_SOURCE_BIN_MISMATCH
        // Exception rather than being silently dropped.
        if (scannedBin is not null && scannedBin.Id == crossDockTask.DestinationBinId)
        {
            await sender.Send(new ConfirmCrossDockDestinationBinCommand(crossDockTaskId, scannedBinCode), cancellationToken);
        }
        else
        {
            await sender.Send(new ConfirmCrossDockSourceBinCommand(crossDockTaskId, scannedBinCode), cancellationToken);
        }
    }
}
