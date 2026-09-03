using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.ReportPickException;

/// <summary>A staff-reported blocking issue (e.g. "PICK_STOCK_NOT_FOUND", "PICK_DAMAGED_GOODS" - free-form
/// reason codes, this feature does not enumerate a closed set), distinct from the system-detected Bin
/// mismatch ConfirmPickListLineCommand itself flags (Business Rule 7, docs/specifications/usecases/
/// warehouse/Picking.md).</summary>
public sealed record ReportPickExceptionCommand(Guid PickListId, Guid PickListLineId, string ExceptionReason) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "ReportException";
    public string? EntityId => PickListLineId.ToString();
}

public sealed class ReportPickExceptionCommandValidator : AbstractValidator<ReportPickExceptionCommand>
{
    public ReportPickExceptionCommandValidator()
    {
        RuleFor(x => x.PickListId).NotEmpty();
        RuleFor(x => x.PickListLineId).NotEmpty();
        RuleFor(x => x.ExceptionReason).NotEmpty();
    }
}

public sealed class ReportPickExceptionCommandHandler(IPickListRepository pickListRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReportPickExceptionCommand>
{
    public async Task Handle(ReportPickExceptionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);
        pickList.ReportExceptionOnLine(request.PickListLineId, request.ExceptionReason, currentUser.UserId);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
