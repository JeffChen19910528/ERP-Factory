using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ResolveCrossDockException;

public sealed record ResolveCrossDockExceptionCommand(Guid CrossDockTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "ResolveException";
    public string? EntityId => CrossDockTaskId.ToString();
}

public sealed class ResolveCrossDockExceptionCommandValidator : AbstractValidator<ResolveCrossDockExceptionCommand>
{
    public ResolveCrossDockExceptionCommandValidator() => RuleFor(x => x.CrossDockTaskId).NotEmpty();
}

public sealed class ResolveCrossDockExceptionCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ResolveCrossDockExceptionCommand>
{
    public async Task Handle(ResolveCrossDockExceptionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var crossDockTask = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        crossDockTask.EnsureBelongsToCompany(companyId);
        crossDockTask.ResolveException(currentUser.UserId);

        crossDockTaskRepository.Update(crossDockTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
