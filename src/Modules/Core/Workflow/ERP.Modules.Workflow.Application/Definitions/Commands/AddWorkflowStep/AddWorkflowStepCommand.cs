using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Definitions.Commands.AddWorkflowStep;

public sealed record AddWorkflowStepCommand(Guid WorkflowDefinitionId, int Level, Guid? ApproverRoleId, Guid? ApproverUserId, int? TimeoutHours)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowDefinition";
    public string Action => "AddStep";
    public string? EntityId => WorkflowDefinitionId.ToString();
}

public sealed class AddWorkflowStepCommandValidator : AbstractValidator<AddWorkflowStepCommand>
{
    public AddWorkflowStepCommandValidator()
    {
        RuleFor(x => x.WorkflowDefinitionId).NotEmpty();
        RuleFor(x => x.Level).GreaterThanOrEqualTo(1);
        RuleFor(x => x)
            .Must(x => x.ApproverRoleId.HasValue || x.ApproverUserId.HasValue)
            .WithMessage("Either ApproverRoleId or ApproverUserId is required.");
    }
}

public sealed class AddWorkflowStepCommandHandler(
    IWorkflowDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddWorkflowStepCommand>
{
    public async Task Handle(AddWorkflowStepCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.WorkflowDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowDefinition", request.WorkflowDefinitionId);

        definition.AddStep(request.Level, request.ApproverRoleId, request.ApproverUserId, request.TimeoutHours, currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
