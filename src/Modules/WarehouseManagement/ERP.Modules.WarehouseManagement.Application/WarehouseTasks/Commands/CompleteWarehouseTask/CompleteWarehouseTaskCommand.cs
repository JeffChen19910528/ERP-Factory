using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CompleteWarehouseTask;

/// <summary>Never calls Inventory's Posting Service - see WarehouseTask's own class doc comment and
/// Business Rule 7 (docs/specifications/usecases/warehouse/WarehouseTask.md): a Bin-to-Bin move within one
/// Warehouse has no Warehouse-level On-Hand effect to post.</summary>
public sealed record CompleteWarehouseTaskCommand(Guid WarehouseTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "Complete";
    public string? EntityId => WarehouseTaskId.ToString();
}

public sealed class CompleteWarehouseTaskCommandValidator : AbstractValidator<CompleteWarehouseTaskCommand>
{
    public CompleteWarehouseTaskCommandValidator() => RuleFor(x => x.WarehouseTaskId).NotEmpty();
}

public sealed class CompleteWarehouseTaskCommandHandler(
    IWarehouseTaskRepository taskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CompleteWarehouseTaskCommand>
{
    public async Task Handle(CompleteWarehouseTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);
        task.Complete(currentUser.UserId);

        taskRepository.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
