using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ResolvePutAwayException;

public sealed record ResolvePutAwayExceptionCommand(Guid PutAwayTaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PutAwayTask";
    public string Action => "ResolveException";
    public string? EntityId => PutAwayTaskId.ToString();
}

public sealed class ResolvePutAwayExceptionCommandValidator : AbstractValidator<ResolvePutAwayExceptionCommand>
{
    public ResolvePutAwayExceptionCommandValidator() => RuleFor(x => x.PutAwayTaskId).NotEmpty();
}

public sealed class ResolvePutAwayExceptionCommandHandler(
    IPutAwayTaskRepository putAwayTaskRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ResolvePutAwayExceptionCommand>
{
    public async Task Handle(ResolvePutAwayExceptionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var putAwayTask = await putAwayTaskRepository.GetByIdAsync(request.PutAwayTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("PutAwayTask", request.PutAwayTaskId);

        putAwayTask.EnsureBelongsToCompany(companyId);
        putAwayTask.ResolveException(currentUser.UserId);

        putAwayTaskRepository.Update(putAwayTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
