using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ConfirmPickListLine;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.EventHandlers;

/// <summary>
/// Subscribes to RF Device Foundation's shared RfScanCommandDispatched notification (Business Rule 9,
/// docs/specifications/usecases/warehouse/Picking.md) - only a project reference to the shared BuildingBlocks
/// contract, never to ERP.Modules.RfDevice.*, mirroring PutAwayRfScanConfirmationHandler exactly. Filters by
/// TargetEntityType == "WarehouseManagement.PickListLine", then - because a PickListLine is an owned child,
/// not independently addressable the way PutAwayTask is - resolves the owning PickList via
/// IPickListRepository.GetByLineIdAsync before re-dispatching to the exact same ConfirmPickListLineCommand a
/// manual UI action would call (zero duplicated confirmation logic).
///
/// A GTIN key in ParsedFields means an Item scan (Product/Lot/Batch/Serial); anything else means a Bin scan
/// (the Value field), exactly like Put-away's own heuristic. Picking additionally reads an optional
/// "Quantity" field (this platform's own chosen ParsedFields key for GS1's AI 30 "Variable Count") - if
/// present and numeric, it becomes the confirmed Quantity for that scan; otherwise Quantity defaults to 1
/// (a picker scans the same item once per unit) - a documented, deliberate simplification (Business Rule 9).
/// </summary>
public sealed class PickRfScanConfirmationHandler(ISender sender, IPickListRepository pickListRepository) : INotificationHandler<RfScanCommandDispatched>
{
    private const string TargetEntityType = "WarehouseManagement.PickListLine";

    public async Task Handle(RfScanCommandDispatched notification, CancellationToken cancellationToken)
    {
        if (notification.TargetEntityType != TargetEntityType || !notification.TargetEntityId.HasValue)
        {
            return;
        }

        var pickListLineId = notification.TargetEntityId.Value;

        var pickList = await pickListRepository.GetByLineIdAsync(pickListLineId, cancellationToken);
        if (pickList is null)
        {
            return;
        }

        var line = pickList.Lines.FirstOrDefault(l => l.Id == pickListLineId);
        if (line is null)
        {
            return;
        }

        if (notification.ParsedFields.TryGetValue("GTIN", out _))
        {
            notification.ParsedFields.TryGetValue("BatchOrLot", out var batchOrLot);
            notification.ParsedFields.TryGetValue("SerialNumber", out var serialNumber);

            var quantity = 1m;
            if (notification.ParsedFields.TryGetValue("Quantity", out var quantityValue) && decimal.TryParse(quantityValue, out var parsedQuantity))
            {
                quantity = parsedQuantity;
            }

            // No Product<->GTIN mapping exists on this platform (Integration Points) - the scanned Item is
            // trusted to be this Line's own Product, mirroring Put-away's identical documented gap. Product
            // is still structurally re-validated by ConfirmPickListLineCommand's own aggregate call.
            await sender.Send(
                new ConfirmPickListLineCommand(pickList.Id, pickListLineId, null, line.ProductId, quantity, batchOrLot, batchOrLot, serialNumber),
                cancellationToken);
            return;
        }

        if (notification.ParsedFields.TryGetValue("Value", out var scannedBinCode))
        {
            await sender.Send(
                new ConfirmPickListLineCommand(pickList.Id, pickListLineId, scannedBinCode, null, null, null, null, null),
                cancellationToken);
        }
    }
}
