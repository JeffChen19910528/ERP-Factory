using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.RejectWorkflowInstance;

public sealed record RejectWorkflowInstanceCommand(Guid WorkflowInstanceId, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Reject";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class RejectWorkflowInstanceCommandValidator : AbstractValidator<RejectWorkflowInstanceCommand>
{
    public RejectWorkflowInstanceCommandValidator()
    {
        RuleFor(x => x.WorkflowInstanceId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty();
    }
}

/// <summary>See ApproveWorkflowInstanceCommandHandler - publishes the same shared outcome contract.</summary>
public sealed class RejectWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    IPublisher publisher) : IRequestHandler<RejectWorkflowInstanceCommand>
{
    public async Task Handle(RejectWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Reject(currentUser.UserId, request.Reason);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await publisher.Publish(
            new ApprovalOutcomeAnnounced(instance.Id, instance.TargetModule, instance.TargetEntityId, IsApproved: false, IsFinal: true, request.Reason),
            cancellationToken);
    }
}
