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

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CompleteCrossDockTask;

/// <summary>
/// Requires CrossDockTask.Status == Confirmed, then - same module, no HTTP hop - also calls the linked
/// WarehouseTask's own existing Complete() (Business Rule 7, docs/specifications/usecases/warehouse/
/// CrossDock.md). Never calls Inventory's Posting Service - a Bin-to-Bin move within one Warehouse has no
/// Warehouse-level On-Hand effect to post, since Inventory's Stock Ledger has no Bin-level granularity yet.
/// </summary>
public sealed record CompleteCrossDockTaskCommand(Guid CrossDockTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "Complete";
    public string? EntityId => CrossDockTaskId.ToString();
}

public sealed class CompleteCrossDockTaskCommandValidator : AbstractValidator<CompleteCrossDockTaskCommand>
{
    public CompleteCrossDockTaskCommandValidator() => RuleFor(x => x.CrossDockTaskId).NotEmpty();
}

public sealed class CompleteCrossDockTaskCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteCrossDockTaskCommand>
{
    public async Task Handle(CompleteCrossDockTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        crossDockTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(crossDockTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", crossDockTask.WarehouseTaskId);

        crossDockTask.Complete(currentUser.UserId);
        warehouseTask.Complete(currentUser.UserId);

        crossDockTaskRepository.Update(crossDockTask);
        warehouseTaskRepository.Update(warehouseTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
