using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockSourceBin;

/// <summary>
/// Shared by an operator's manual UI action and by CrossDockRfScanConfirmationHandler (Business Rule 11,
/// docs/specifications/usecases/warehouse/CrossDock.md) - no confirmation logic is duplicated between the
/// automated and manual paths. Both Bins are always Directed at Create (Business Rule 5), so a mismatch is
/// always flagged as an Exception - there is no Manual-substitution acceptance path Put-away has.
/// </summary>
public sealed record ConfirmCrossDockSourceBinCommand(Guid CrossDockTaskId, string ScannedBinCode) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "ConfirmSourceBin";
    public string? EntityId => CrossDockTaskId.ToString();
}

public sealed class ConfirmCrossDockSourceBinCommandValidator : AbstractValidator<ConfirmCrossDockSourceBinCommand>
{
    public ConfirmCrossDockSourceBinCommandValidator()
    {
        RuleFor(x => x.CrossDockTaskId).NotEmpty();
        RuleFor(x => x.ScannedBinCode).NotEmpty();
    }
}

public sealed class ConfirmCrossDockSourceBinCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IBinRepository binRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ConfirmCrossDockSourceBinCommand>
{
    public async Task Handle(ConfirmCrossDockSourceBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        crossDockTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(crossDockTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", crossDockTask.WarehouseTaskId);

        var scannedBin = await binRepository.GetByCodeAsync(warehouseTask.WarehouseId, request.ScannedBinCode, cancellationToken)
            ?? throw new DomainException("BIN_NOT_FOUND", $"No Bin with Code '{request.ScannedBinCode}' exists in this Warehouse.");

        var isMatch = scannedBin.Id == crossDockTask.SourceBinId;

        crossDockTask.RecordSourceBinConfirmation(isMatch, currentUser.UserId);

        crossDockTaskRepository.Update(crossDockTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
