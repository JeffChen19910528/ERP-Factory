using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using PickListStatus = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListStatus;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Commands.CreateWave;

/// <summary>
/// Manual Wave Generation - the caller supplies the exact PickListId list (Business Rule 2, docs/
/// specifications/usecases/warehouse/WavePicking.md). Every supplied PickListId is checked once here
/// (Business Rule 3): must exist and belong to the same Company, must have Status == Pending, must belong to
/// the WarehouseId given on this command, and must not already be a member of another Company Wave whose own
/// Status is Draft or Released. All three specific eligibility failures raise their own documented error
/// code before Wave.Create (which itself only guards structural invariants) is ever called.
/// </summary>
public sealed record CreateWaveCommand(Guid WarehouseId, IReadOnlyCollection<Guid> PickListIds, WavePriority Priority, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Wave";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateWaveCommandValidator : AbstractValidator<CreateWaveCommand>
{
    public CreateWaveCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.PickListIds).NotEmpty();
    }
}

public sealed class CreateWaveCommandHandler(IPickListRepository pickListRepository, IWaveRepository waveRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateWaveCommand, Guid>
{
    public async Task<Guid> Handle(CreateWaveCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var distinctPickListIds = request.PickListIds.Distinct().ToList();
        var activeMemberPickListIds = await waveRepository.GetActiveMemberPickListIdsAsync(companyId, cancellationToken);

        var members = new List<WaveLineInput>();

        foreach (var pickListId in distinctPickListIds)
        {
            var pickList = await pickListRepository.GetByIdAsync(pickListId, cancellationToken)
                ?? throw new EntityNotFoundException("PickList", pickListId);

            if (pickList.CompanyId != companyId)
            {
                throw new EntityNotFoundException("PickList", pickListId);
            }

            if (pickList.Status != PickListStatus.Pending)
            {
                throw new BusinessRuleViolationException(
                    "WAVE_PICK_LIST_NOT_PENDING", $"Pick List '{pickListId}' is not Pending and cannot join a Wave.");
            }

            if (pickList.WarehouseId != request.WarehouseId)
            {
                throw new BusinessRuleViolationException(
                    "WAVE_PICK_LIST_WAREHOUSE_MISMATCH", $"Pick List '{pickListId}' does not belong to Warehouse '{request.WarehouseId}'.");
            }

            if (activeMemberPickListIds.Contains(pickListId))
            {
                throw new BusinessRuleViolationException(
                    "WAVE_PICK_LIST_ALREADY_ASSIGNED", $"Pick List '{pickListId}' already belongs to another active Wave.");
            }

            members.Add(new WaveLineInput(pickList.Id, pickList.ShipmentId));
        }

        var wave = WaveAggregate.Create(
            currentUser.TenantId, companyId, request.WarehouseId, request.Priority, request.Remark, members, currentUser.UserId);

        waveRepository.Add(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return wave.Id;
    }
}
