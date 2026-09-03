using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.WarehouseManagement.Domain.Picking.Events;
using ERP.SharedKernel.Domain;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using PickListStatus = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListStatus;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;

namespace ERP.Modules.WarehouseManagement.Application.Waves.EventHandlers;

/// <summary>
/// Wave Completion is derived automatically, never a direct command (Business Rule 7, docs/specifications/
/// usecases/warehouse/WavePicking.md). Subscribes to Picking's own same-module PickListCompleted domain
/// event (ERP.Modules.WarehouseManagement.Domain.Picking.Events - both aggregates live in the same module/
/// assembly, so no BuildingBlocks-shared notification is needed). On every completed Pick List, checks
/// whether it belongs to a Released Wave and, if so, whether every other member of that same Wave has also
/// already reached Completed; if so, calls Wave.Complete(). A system actor id is used since there is no human
/// actor behind this derived transition (mirrors StockTransferWorkflowOutcomeHandler's identical precedent).
///
/// This handler never calls IWaveRepository.Update for a Wave whose members are not yet all Completed - it
/// simply returns, leaving the Wave Released indefinitely, exactly as Business Rule 7's acceptance criteria
/// requires.
/// </summary>
public sealed class WaveCompletionEventHandler(IWaveRepository waveRepository, IPickListRepository pickListRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<DomainEventNotification<PickListCompleted>>
{
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(DomainEventNotification<PickListCompleted> notification, CancellationToken cancellationToken)
    {
        var pickListId = notification.DomainEvent.PickListId;

        var wave = await waveRepository.GetByMemberPickListIdAsync(pickListId, cancellationToken);
        if (wave is null || wave.Status != WaveStatus.Released)
        {
            return;
        }

        foreach (var member in wave.Lines)
        {
            var memberPickList = await pickListRepository.GetByIdAsync(member.PickListId, cancellationToken);
            if (memberPickList is null || memberPickList.Status != PickListStatus.Completed)
            {
                return;
            }
        }

        wave.Complete(SystemActorId);
        waveRepository.Update(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
