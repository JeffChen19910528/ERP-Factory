using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.ResolvePickListLineException;

/// <summary>A Supervisor decision to accept the confirmed reality and retry - discards any partial
/// confirmation on the Line, but retains PickedQuantity accumulated from prior successful confirm calls
/// (Business Rule 7, docs/specifications/usecases/warehouse/Picking.md), a deliberate divergence from
/// Put-away's own Business Rule 6.</summary>
public sealed record ResolvePickListLineExceptionCommand(Guid PickListId, Guid PickListLineId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "ResolveLineException";
    public string? EntityId => PickListLineId.ToString();
}

public sealed class ResolvePickListLineExceptionCommandValidator : AbstractValidator<ResolvePickListLineExceptionCommand>
{
    public ResolvePickListLineExceptionCommandValidator()
    {
        RuleFor(x => x.PickListId).NotEmpty();
        RuleFor(x => x.PickListLineId).NotEmpty();
    }
}

public sealed class ResolvePickListLineExceptionCommandHandler(
    IPickListRepository pickListRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ResolvePickListLineExceptionCommand>
{
    public async Task Handle(ResolvePickListLineExceptionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);
        pickList.ResolveLineException(request.PickListLineId, currentUser.UserId);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
