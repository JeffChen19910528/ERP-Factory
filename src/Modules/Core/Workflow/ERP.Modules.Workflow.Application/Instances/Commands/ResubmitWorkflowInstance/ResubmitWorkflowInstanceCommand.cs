using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.ResubmitWorkflowInstance;

public sealed record ResubmitWorkflowInstanceCommand(Guid WorkflowInstanceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Resubmit";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class ResubmitWorkflowInstanceCommandValidator : AbstractValidator<ResubmitWorkflowInstanceCommand>
{
    public ResubmitWorkflowInstanceCommandValidator() => RuleFor(x => x.WorkflowInstanceId).NotEmpty();
}

public sealed class ResubmitWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ResubmitWorkflowInstanceCommand>
{
    public async Task Handle(ResubmitWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Resubmit(currentUser.UserId);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
