using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayBin;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayItem;
using MediatR;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.EventHandlers;

/// <summary>
/// Subscribes to RF Device Foundation's shared RfScanCommandDispatched notification (Business Rule 8,
/// docs/specifications/usecases/warehouse/PutAway.md) - the only reference in this entire feature to
/// anything RF-Device-related, and it is a BuildingBlocks-hosted type, never a project reference to
/// ERP.Modules.RfDevice.*. Filters by TargetEntityType, resolves the PutAwayTask by TargetEntityId, infers
/// scan role from ParsedFields' own shape (a GTIN key means an Item/GS1 scan; anything else means a Bin
/// scan - Business Rule 10), and re-dispatches to the exact same Confirm commands an operator's manual UI
/// action would call (Business Rule 11) - zero duplicated confirmation logic.
/// </summary>
public sealed class PutAwayRfScanConfirmationHandler(ISender sender) : INotificationHandler<RfScanCommandDispatched>
{
    private const string TargetEntityType = "WarehouseManagement.PutAwayTask";

    public async Task Handle(RfScanCommandDispatched notification, CancellationToken cancellationToken)
    {
        if (notification.TargetEntityType != TargetEntityType || !notification.TargetEntityId.HasValue)
        {
            return;
        }

        var putAwayTaskId = notification.TargetEntityId.Value;

        if (notification.ParsedFields.TryGetValue("GTIN", out _))
        {
            notification.ParsedFields.TryGetValue("BatchOrLot", out var batchOrLot);
            notification.ParsedFields.TryGetValue("SerialNumber", out var serialNumber);

            // GS1's own AI 10 ("BatchOrLot") is a single field - it does not distinguish Lot from Batch the
            // way this platform's WarehouseTask does. The same scanned value is compared against whichever
            // of WarehouseTask's own LotNumber/BatchNumber is actually populated (ConfirmPutAwayItemCommand's
            // own FieldMatches treats a blank expected field as "no expectation" - Business Rule 5).
            await sender.Send(new ConfirmPutAwayItemCommand(putAwayTaskId, batchOrLot, batchOrLot, serialNumber), cancellationToken);
            return;
        }

        if (notification.ParsedFields.TryGetValue("Value", out var scannedBinCode))
        {
            await sender.Send(new ConfirmPutAwayBinCommand(putAwayTaskId, scannedBinCode), cancellationToken);
        }
    }
}
