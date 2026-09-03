using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CancelWarehouseTask;

public sealed record CancelWarehouseTaskCommand(Guid WarehouseTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "Cancel";
    public string? EntityId => WarehouseTaskId.ToString();
}

public sealed class CancelWarehouseTaskCommandValidator : AbstractValidator<CancelWarehouseTaskCommand>
{
    public CancelWarehouseTaskCommandValidator() => RuleFor(x => x.WarehouseTaskId).NotEmpty();
}

public sealed class CancelWarehouseTaskCommandHandler(
    IWarehouseTaskRepository taskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelWarehouseTaskCommand>
{
    public async Task Handle(CancelWarehouseTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);
        task.Cancel(currentUser.UserId);

        taskRepository.Update(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
