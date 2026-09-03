using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;

public sealed record AssignWarehouseTaskCommand(Guid WarehouseTaskId, Guid AssignedToUserId, string AssignedToUserName)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "Assign";
    public string? EntityId => WarehouseTaskId.ToString();
}

public sealed class AssignWarehouseTaskCommandValidator : AbstractValidator<AssignWarehouseTaskCommand>
{
    public AssignWarehouseTaskCommandValidator()
    {
        RuleFor(x => x.WarehouseTaskId).NotEmpty();
        RuleFor(x => x.AssignedToUserId).NotEmpty();
        RuleFor(x => x.AssignedToUserName).NotEmpty();
    }
}

public sealed class AssignWarehouseTaskCommandHandler(
    IWarehouseTaskRepository taskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<AssignWarehouseTaskCommand>
{
    public async Task Handle(AssignWarehouseTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);
        task.Assign(request.AssignedToUserId, request.AssignedToUserName, currentUser.UserId);

        taskRepository.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
