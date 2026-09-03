using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.CancelWorkflowInstance;

public sealed record CancelWorkflowInstanceCommand(Guid WorkflowInstanceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Cancel";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class CancelWorkflowInstanceCommandValidator : AbstractValidator<CancelWorkflowInstanceCommand>
{
    public CancelWorkflowInstanceCommandValidator() => RuleFor(x => x.WorkflowInstanceId).NotEmpty();
}

public sealed class CancelWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CancelWorkflowInstanceCommand>
{
    public async Task Handle(CancelWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Cancel(currentUser.UserId);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
