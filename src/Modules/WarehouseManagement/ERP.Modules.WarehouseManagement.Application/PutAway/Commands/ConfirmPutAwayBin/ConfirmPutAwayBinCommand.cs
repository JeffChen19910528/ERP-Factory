using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayBin;

/// <summary>
/// Shared by an operator's manual UI action and by PutAwayRfScanConfirmationHandler (Business Rule 11,
/// docs/specifications/usecases/warehouse/PutAway.md) - no confirmation logic is duplicated between the
/// automated and manual paths.
/// </summary>
public sealed record ConfirmPutAwayBinCommand(Guid PutAwayTaskId, string ScannedBinCode) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PutAwayTask";
    public string Action => "ConfirmBin";
    public string? EntityId => PutAwayTaskId.ToString();
}

public sealed class ConfirmPutAwayBinCommandValidator : AbstractValidator<ConfirmPutAwayBinCommand>
{
    public ConfirmPutAwayBinCommandValidator()
    {
        RuleFor(x => x.PutAwayTaskId).NotEmpty();
        RuleFor(x => x.ScannedBinCode).NotEmpty();
    }
}

public sealed class ConfirmPutAwayBinCommandHandler(
    IPutAwayTaskRepository putAwayTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IBinRepository binRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ConfirmPutAwayBinCommand>
{
    public async Task Handle(ConfirmPutAwayBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var putAwayTask = await putAwayTaskRepository.GetByIdAsync(request.PutAwayTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("PutAwayTask", request.PutAwayTaskId);

        putAwayTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(putAwayTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", putAwayTask.WarehouseTaskId);

        var scannedBin = await binRepository.GetByCodeAsync(warehouseTask.WarehouseId, request.ScannedBinCode, cancellationToken)
            ?? throw new DomainException("BIN_NOT_FOUND", $"No Bin with Code '{request.ScannedBinCode}' exists in this Warehouse.");

        // Directed Put-away must go exactly where directed; Manual accepts any Bin as a substitution, not a
        // mismatch (Business Rule 4).
        var isMatch = !putAwayTask.IsDirected || scannedBin.Id == putAwayTask.SuggestedBinId;

        putAwayTask.RecordBinConfirmation(scannedBin.Id, isMatch, currentUser.UserId);

        putAwayTaskRepository.Update(putAwayTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
