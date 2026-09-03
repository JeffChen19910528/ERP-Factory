using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.ReleaseWave;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.EventHandlers;

/// <summary>
/// RF Integration - Release only, reusing the existing shared notification exactly (Business Rule 10,
/// docs/specifications/usecases/warehouse/WavePicking.md). Only a project reference to the shared
/// BuildingBlocks contract, never to ERP.Modules.RfDevice.* - mirrors PickRfScanConfirmationHandler/
/// PutAwayRfScanConfirmationHandler exactly. Filters TargetEntityType == "WarehouseManagement.Wave", then
/// re-dispatches to the exact same ReleaseWaveCommand a manual UI action would call - a Wave label scan and a
/// manual Release button press are structurally the same action. No other Wave action is RF-scan-triggered
/// this sprint.
///
/// A TargetEntityType other than "WarehouseManagement.Wave", or a TargetEntityId absent/not resolving to an
/// existing Wave, is silently ignored (Edge Cases) - ReleaseWaveCommand itself is left to surface its own
/// ordinary WAVE_INVALID_TRANSITION guard if the resolved Wave is not Draft.
/// </summary>
public sealed class WaveRfScanConfirmationHandler(ISender sender, IWaveRepository waveRepository) : INotificationHandler<RfScanCommandDispatched>
{
    private const string TargetEntityType = "WarehouseManagement.Wave";

    public async Task Handle(RfScanCommandDispatched notification, CancellationToken cancellationToken)
    {
        if (notification.TargetEntityType != TargetEntityType || !notification.TargetEntityId.HasValue)
        {
            return;
        }

        var waveId = notification.TargetEntityId.Value;

        var wave = await waveRepository.GetByIdAsync(waveId, cancellationToken);
        if (wave is null)
        {
            return;
        }

        await sender.Send(new ReleaseWaveCommand(waveId), cancellationToken);
    }
}
