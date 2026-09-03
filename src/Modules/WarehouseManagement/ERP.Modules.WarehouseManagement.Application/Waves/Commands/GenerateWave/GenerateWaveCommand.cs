using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Commands.GenerateWave;

/// <summary>
/// Automatic Wave Generation (Business Rule 2, docs/specifications/usecases/warehouse/WavePicking.md) - no
/// caller-supplied PickListId list; this handler selects eligible Pick Lists itself: every Pending Pick List
/// in the given WarehouseId, not already a member of another active (Draft/Released) Wave, ordered oldest-
/// CreatedAt-first (fair FIFO), capped at MaxPickLists - then calls the exact same Wave.Create factory Manual
/// Wave Generation uses. No separate domain concept exists for "automatic" vs "manual" Waves once created.
/// </summary>
public sealed record GenerateWaveCommand(Guid WarehouseId, int MaxPickLists, WavePriority Priority, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Wave";
    public string Action => "Generate";
    public string? EntityId => null;
}

public sealed class GenerateWaveCommandValidator : AbstractValidator<GenerateWaveCommand>
{
    public GenerateWaveCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.MaxPickLists).GreaterThan(0);
    }
}

public sealed class GenerateWaveCommandHandler(IPickListRepository pickListRepository, IWaveRepository waveRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<GenerateWaveCommand, Guid>
{
    public async Task<Guid> Handle(GenerateWaveCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pendingPickLists = await pickListRepository.GetPendingByWarehouseIdAsync(companyId, request.WarehouseId, cancellationToken);
        var activeMemberPickListIds = await waveRepository.GetActiveMemberPickListIdsAsync(companyId, cancellationToken);

        // ThenBy(Id) is a deterministic tie-breaker only - CreatedAt is the fairness key Business Rule 2
        // documents; two Pick Lists created within the same clock tick (a real possibility given ordinary
        // system timer resolution) would otherwise sort in an unspecified, storage-order-dependent sequence.
        var eligiblePickLists = pendingPickLists
            .Where(p => !activeMemberPickListIds.Contains(p.Id))
            .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
            .Take(request.MaxPickLists)
            .ToList();

        if (eligiblePickLists.Count == 0)
        {
            throw new BusinessRuleViolationException(
                "WAVE_NO_ELIGIBLE_PICK_LISTS", "No eligible Pending Pick List was found for this Warehouse.");
        }

        var members = eligiblePickLists.Select(p => new WaveLineInput(p.Id, p.ShipmentId)).ToList();

        var wave = WaveAggregate.Create(
            currentUser.TenantId, companyId, request.WarehouseId, request.Priority, request.Remark, members, currentUser.UserId);

        waveRepository.Add(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return wave.Id;
    }
}
