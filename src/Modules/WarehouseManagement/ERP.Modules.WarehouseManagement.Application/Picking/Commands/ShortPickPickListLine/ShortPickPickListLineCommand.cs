using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.ShortPickPickListLine;

/// <summary>An explicit "I cannot pick the remaining quantity" declaration - the only way a Line reaches a
/// terminal state without fulfilling its full RequestedQuantity (Business Rule 4, docs/specifications/
/// usecases/warehouse/Picking.md).</summary>
public sealed record ShortPickPickListLineCommand(Guid PickListId, Guid PickListLineId, string ShortPickReason) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "ShortPickLine";
    public string? EntityId => PickListLineId.ToString();
}

public sealed class ShortPickPickListLineCommandValidator : AbstractValidator<ShortPickPickListLineCommand>
{
    public ShortPickPickListLineCommandValidator()
    {
        RuleFor(x => x.PickListId).NotEmpty();
        RuleFor(x => x.PickListLineId).NotEmpty();
        RuleFor(x => x.ShortPickReason).NotEmpty();
    }
}

public sealed class ShortPickPickListLineCommandHandler(IPickListRepository pickListRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ShortPickPickListLineCommand>
{
    public async Task Handle(ShortPickPickListLineCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);
        pickList.ShortPickLine(request.PickListLineId, request.ShortPickReason, currentUser.UserId);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
