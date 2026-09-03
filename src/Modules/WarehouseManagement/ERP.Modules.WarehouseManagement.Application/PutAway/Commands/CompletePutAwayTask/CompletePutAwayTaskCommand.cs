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

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CompletePutAwayTask;

/// <summary>
/// Requires PutAwayTask.Status == Confirmed, then - same module, no HTTP hop - also calls the linked
/// WarehouseTask's own existing Complete() (Business Rule 7, docs/specifications/usecases/warehouse/
/// PutAway.md). Never calls Inventory's Posting Service, identical reasoning to Warehouse Task's own
/// Business Rule 7: a Bin-to-Bin/dock-to-Bin move within one Warehouse has no Warehouse-level On-Hand
/// effect to post.
/// </summary>
public sealed record CompletePutAwayTaskCommand(Guid PutAwayTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PutAwayTask";
    public string Action => "Complete";
    public string? EntityId => PutAwayTaskId.ToString();
}

public sealed class CompletePutAwayTaskCommandValidator : AbstractValidator<CompletePutAwayTaskCommand>
{
    public CompletePutAwayTaskCommandValidator() => RuleFor(x => x.PutAwayTaskId).NotEmpty();
}

public sealed class CompletePutAwayTaskCommandHandler(
    IPutAwayTaskRepository putAwayTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompletePutAwayTaskCommand>
{
    public async Task Handle(CompletePutAwayTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var putAwayTask = await putAwayTaskRepository.GetByIdAsync(request.PutAwayTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("PutAwayTask", request.PutAwayTaskId);

        putAwayTask.EnsureBelongsToCompany(companyId);

        var warehouseTask = await warehouseTaskRepository.GetByIdAsync(putAwayTask.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", putAwayTask.WarehouseTaskId);

        putAwayTask.Complete(currentUser.UserId);
        warehouseTask.Complete(currentUser.UserId);

        putAwayTaskRepository.Update(putAwayTask);
        warehouseTaskRepository.Update(warehouseTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
