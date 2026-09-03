using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.RfDevice.Domain.ScanCommands;
using MediatR;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Services;

/// <summary>
/// Publishes the shared, cross-module RfScanCommandDispatched notification (Business Rule 8,
/// docs/specifications/usecases/warehouse/PutAway.md) whenever a scan reaches Dispatched - the exact same
/// pattern ApproveWorkflowInstanceCommandHandler already uses for ApprovalOutcomeAnnounced. Only publishes
/// once persistence already succeeded (called after unitOfWork.SaveChangesAsync).
/// </summary>
public static class RfScanCommandDispatchPublisher
{
    public static Task PublishIfDispatchedAsync(RfScanCommandAggregate scanCommand, IPublisher publisher, CancellationToken cancellationToken)
    {
        if (scanCommand.Status != RfScanCommandStatus.Dispatched)
        {
            return Task.CompletedTask;
        }

        var fields = scanCommand.ParsedFields.ToDictionary(f => f.Key, f => f.Value);

        return publisher.Publish(
            new RfScanCommandDispatched(
                scanCommand.Id, scanCommand.TenantId, scanCommand.CompanyId, scanCommand.DeviceId, scanCommand.SessionId,
                scanCommand.TargetEntityType, scanCommand.TargetEntityId, scanCommand.RawValue, scanCommand.Symbology.ToString(), fields),
            cancellationToken);
    }
}
