using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockItem;

/// <summary>
/// Shared by an operator's manual UI action and by CrossDockRfScanConfirmationHandler (Business Rule 11,
/// docs/specifications/usecases/warehouse/CrossDock.md). ProductId is compared against the linked
/// WarehouseTask's own ProductId - any mismatch is a hard rejection (CROSS_DOCK_PRODUCT_MISMATCH, thrown
/// before the aggregate is ever touched, so no state changes - Business Rule 5/Acceptance Criteria), never
/// an Exception. Lot/Batch/Serial are compared against the linked WarehouseTask's own recorded values -
/// any field the WarehouseTask itself left blank has no expectation and always matches; any field it does
/// carry must match exactly (trimmed, case-insensitive) or the Task moves to Exception
/// (CROSS_DOCK_ITEM_MISMATCH).
/// </summary>
public sealed record ConfirmCrossDockItemCommand(Guid CrossDockTaskId, Guid ProductId, string? LotNumber, string? BatchNumber, string? SerialNumbers)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "ConfirmItem";
    public string? EntityId => CrossDockTaskId.ToString();
}

public sealed class ConfirmCrossDockItemCommandValidator : AbstractValidator<ConfirmCrossDockItemCommand>
{
    public ConfirmCrossDockItemCommandValidator()
    {
        RuleFor(x => x.CrossDockTaskId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
    }
}

public sealed class ConfirmCrossDockItemCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ConfirmCrossDockItemCommand>
{
    public async Task Handle(ConfirmCrossDockItemCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        crossDockTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(crossDockTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", crossDockTask.WarehouseTaskId);

        if (request.ProductId != warehouseTask.ProductId)
        {
            throw new BusinessRuleViolationException(
                "CROSS_DOCK_PRODUCT_MISMATCH", "The scanned/typed Product does not match this Task's own Product.");
        }

        var isVariantMatch = FieldMatches(warehouseTask.LotNumber, request.LotNumber)
            && FieldMatches(warehouseTask.BatchNumber, request.BatchNumber)
            && FieldMatches(warehouseTask.SerialNumbers, request.SerialNumbers);

        crossDockTask.RecordItemConfirmation(request.LotNumber, request.BatchNumber, request.SerialNumbers, isVariantMatch, currentUser.UserId);

        crossDockTaskRepository.Update(crossDockTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static bool FieldMatches(string? expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(expected))
        {
            return true;
        }

        return string.Equals(expected.Trim(), actual?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
