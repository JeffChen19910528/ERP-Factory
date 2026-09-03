using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.ApproveWorkflowInstance;

public sealed record ApproveWorkflowInstanceCommand(Guid WorkflowInstanceId, string? Comment) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Approve";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class ApproveWorkflowInstanceCommandValidator : AbstractValidator<ApproveWorkflowInstanceCommand>
{
    public ApproveWorkflowInstanceCommandValidator() => RuleFor(x => x.WorkflowInstanceId).NotEmpty();
}

/// <summary>
/// After saving, publishes the shared ApprovalOutcomeAnnounced notification (not just the internal
/// WorkflowInstanceApproved domain event) so that any business module can react without taking a
/// compile-time dependency on Workflow.Domain - see ApprovalOutcomeAnnounced's own doc comment.
/// </summary>
public sealed class ApproveWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    IPublisher publisher) : IRequestHandler<ApproveWorkflowInstanceCommand>
{
    public async Task Handle(ApproveWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Approve(currentUser.UserId, request.Comment);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var isFinal = instance.State == WorkflowState.Approved;
        await publisher.Publish(
            new ApprovalOutcomeAnnounced(instance.Id, instance.TargetModule, instance.TargetEntityId, IsApproved: true, isFinal, Reason: request.Comment),
            cancellationToken);
    }
}
