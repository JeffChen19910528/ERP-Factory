using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.CompleteWorkflowInstance;

/// <summary>Called by the owning business module once it has acted on the Approved instance (e.g. Sales after inventory reservation).</summary>
public sealed record CompleteWorkflowInstanceCommand(Guid WorkflowInstanceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Complete";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class CompleteWorkflowInstanceCommandValidator : AbstractValidator<CompleteWorkflowInstanceCommand>
{
    public CompleteWorkflowInstanceCommandValidator() => RuleFor(x => x.WorkflowInstanceId).NotEmpty();
}

public sealed class CompleteWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteWorkflowInstanceCommand>
{
    public async Task Handle(CompleteWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Complete(currentUser.UserId);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
