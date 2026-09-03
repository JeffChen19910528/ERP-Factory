using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;

public sealed record StartWarehouseTaskCommand(Guid WarehouseTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "Start";
    public string? EntityId => WarehouseTaskId.ToString();
}

public sealed class StartWarehouseTaskCommandValidator : AbstractValidator<StartWarehouseTaskCommand>
{
    public StartWarehouseTaskCommandValidator() => RuleFor(x => x.WarehouseTaskId).NotEmpty();
}

public sealed class StartWarehouseTaskCommandHandler(
    IWarehouseTaskRepository taskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<StartWarehouseTaskCommand>
{
    public async Task Handle(StartWarehouseTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);
        task.Start(currentUser.UserId);

        taskRepository.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
