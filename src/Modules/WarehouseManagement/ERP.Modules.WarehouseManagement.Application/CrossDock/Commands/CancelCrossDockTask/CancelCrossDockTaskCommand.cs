using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CancelCrossDockTask;

/// <summary>
/// Available from any non-terminal Status - Identified/Confirmed/Exception, not Completed (Business Rule 9,
/// docs/specifications/usecases/warehouse/CrossDock.md). Never cascades to the linked WarehouseTask - a
/// Supervisor who wants the underlying WarehouseTask cancelled too must call its own existing Cancel action
/// independently, mirroring CancelWaveCommand's own identical "never cascades" discipline toward its member
/// Pick Lists.
/// </summary>
public sealed record CancelCrossDockTaskCommand(Guid CrossDockTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "Cancel";
    public string? EntityId => CrossDockTaskId.ToString();
}

public sealed class CancelCrossDockTaskCommandValidator : AbstractValidator<CancelCrossDockTaskCommand>
{
    public CancelCrossDockTaskCommandValidator() => RuleFor(x => x.CrossDockTaskId).NotEmpty();
}

public sealed class CancelCrossDockTaskCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelCrossDockTaskCommand>
{
    public async Task Handle(CancelCrossDockTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        crossDockTask.EnsureBelongsToCompany(companyId);
        crossDockTask.Cancel(currentUser.UserId);

        crossDockTaskRepository.Update(crossDockTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
