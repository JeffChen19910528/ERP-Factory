using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.CancelPickList;

/// <summary>Only while Status == Pending - no Line yet confirmed/started (Business Rule 11,
/// docs/specifications/usecases/warehouse/Picking.md). Once picking has begun, cancelling requires
/// cancelling the underlying Shipment instead (out of this feature's scope).</summary>
public sealed record CancelPickListCommand(Guid PickListId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "Cancel";
    public string? EntityId => PickListId.ToString();
}

public sealed class CancelPickListCommandValidator : AbstractValidator<CancelPickListCommand>
{
    public CancelPickListCommandValidator() => RuleFor(x => x.PickListId).NotEmpty();
}

public sealed class CancelPickListCommandHandler(IPickListRepository pickListRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelPickListCommand>
{
    public async Task Handle(CancelPickListCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);
        pickList.Cancel(currentUser.UserId);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
