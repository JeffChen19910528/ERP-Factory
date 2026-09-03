using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.CompletePickList;

/// <summary>
/// Requires every PickListLine already Picked or ShortPicked (Business Rule 8, docs/specifications/
/// usecases/warehouse/Picking.md - PickList.Complete() itself throws PICK_LIST_HAS_INCOMPLETE_LINES
/// otherwise, before anything else in this handler runs). On success: completes every linked WarehouseTask
/// in the same handler (same module, no HTTP hop), then calls the new
/// IShipmentPickingService.ConfirmPickingAsync exactly once for this Pick List's own ShipmentId - the
/// platform's first Warehouse-Management-writes-to-Sales interaction. This never calls Inventory's Posting
/// Service - identical reasoning to Warehouse Task's/Put-away's own guarantee (no Bin-level On-Hand tracking
/// exists to post against).
///
/// The Sales call happens before UnitOfWork.SaveChangesAsync: if it throws, this handler's own EF change
/// tracker is discarded without ever calling SaveChanges, so PickList.Status and every linked
/// WarehouseTask.Status remain exactly as they were on disk (InProgress) - safe to retry once Sales is
/// reachable again (Edge Cases).
/// </summary>
public sealed record CompletePickListCommand(Guid PickListId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "Complete";
    public string? EntityId => PickListId.ToString();
}

public sealed class CompletePickListCommandValidator : AbstractValidator<CompletePickListCommand>
{
    public CompletePickListCommandValidator() => RuleFor(x => x.PickListId).NotEmpty();
}

public sealed class CompletePickListCommandHandler(
    IPickListRepository pickListRepository, IWarehouseTaskRepository warehouseTaskRepository,
    IShipmentPickingService shipmentPickingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CompletePickListCommand>
{
    public async Task Handle(CompletePickListCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);

        // Throws PICK_LIST_HAS_INCOMPLETE_LINES here, before any WarehouseTask/Sales side-effect is
        // attempted, if any Line is not yet terminal.
        pickList.Complete(currentUser.UserId);

        foreach (var line in pickList.Lines)
        {
            var warehouseTask = await warehouseTaskRepository.GetByIdAsync(line.WarehouseTaskId, cancellationToken)
                ?? throw new EntityNotFoundException("WarehouseTask", line.WarehouseTaskId);

            warehouseTask.Complete(currentUser.UserId);
            warehouseTaskRepository.Update(warehouseTask);
        }

        // Deliberately before SaveChangesAsync - see this type's own doc comment.
        await shipmentPickingService.ConfirmPickingAsync(pickList.ShipmentId, cancellationToken);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
