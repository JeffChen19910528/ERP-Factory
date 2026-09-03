using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayItem;

/// <summary>
/// Shared by an operator's manual UI action and by PutAwayRfScanConfirmationHandler (Business Rule 11,
/// docs/specifications/usecases/warehouse/PutAway.md). Compares the supplied Lot/Batch/Serial against the
/// linked WarehouseTask's own recorded values (Business Rule 5) - any field the WarehouseTask itself left
/// blank has no expectation and always matches; any field it does carry must match exactly (trimmed,
/// case-insensitive).
/// </summary>
public sealed record ConfirmPutAwayItemCommand(Guid PutAwayTaskId, string? LotNumber, string? BatchNumber, string? SerialNumbers)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PutAwayTask";
    public string Action => "ConfirmItem";
    public string? EntityId => PutAwayTaskId.ToString();
}

public sealed class ConfirmPutAwayItemCommandValidator : AbstractValidator<ConfirmPutAwayItemCommand>
{
    public ConfirmPutAwayItemCommandValidator() => RuleFor(x => x.PutAwayTaskId).NotEmpty();
}

public sealed class ConfirmPutAwayItemCommandHandler(
    IPutAwayTaskRepository putAwayTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ConfirmPutAwayItemCommand>
{
    public async Task Handle(ConfirmPutAwayItemCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var putAwayTask = await putAwayTaskRepository.GetByIdAsync(request.PutAwayTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("PutAwayTask", request.PutAwayTaskId);

        putAwayTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(putAwayTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", putAwayTask.WarehouseTaskId);

        var isMatch = FieldMatches(warehouseTask.LotNumber, request.LotNumber)
            && FieldMatches(warehouseTask.BatchNumber, request.BatchNumber)
            && FieldMatches(warehouseTask.SerialNumbers, request.SerialNumbers);

        putAwayTask.RecordItemConfirmation(request.LotNumber, request.BatchNumber, request.SerialNumbers, isMatch, currentUser.UserId);

        putAwayTaskRepository.Update(putAwayTask);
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
