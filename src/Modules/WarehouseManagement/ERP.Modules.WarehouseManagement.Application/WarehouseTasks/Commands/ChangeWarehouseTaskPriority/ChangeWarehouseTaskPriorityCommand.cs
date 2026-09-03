using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.ChangeWarehouseTaskPriority;

public sealed record ChangeWarehouseTaskPriorityCommand(Guid WarehouseTaskId, WarehouseTaskPriority Priority)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "ChangePriority";
    public string? EntityId => WarehouseTaskId.ToString();
}

public sealed class ChangeWarehouseTaskPriorityCommandValidator : AbstractValidator<ChangeWarehouseTaskPriorityCommand>
{
    public ChangeWarehouseTaskPriorityCommandValidator() => RuleFor(x => x.WarehouseTaskId).NotEmpty();
}

public sealed class ChangeWarehouseTaskPriorityCommandHandler(
    IWarehouseTaskRepository taskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ChangeWarehouseTaskPriorityCommand>
{
    public async Task Handle(ChangeWarehouseTaskPriorityCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);
        task.ChangePriority(request.Priority, currentUser.UserId);

        taskRepository.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
