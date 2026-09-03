using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Definitions.Commands.DisableWorkflowDefinition;

public sealed record DisableWorkflowDefinitionCommand(Guid WorkflowDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowDefinition";
    public string Action => "Disable";
    public string? EntityId => WorkflowDefinitionId.ToString();
}

public sealed class DisableWorkflowDefinitionCommandValidator : AbstractValidator<DisableWorkflowDefinitionCommand>
{
    public DisableWorkflowDefinitionCommandValidator() => RuleFor(x => x.WorkflowDefinitionId).NotEmpty();
}

public sealed class DisableWorkflowDefinitionCommandHandler(
    IWorkflowDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DisableWorkflowDefinitionCommand>
{
    public async Task Handle(DisableWorkflowDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.WorkflowDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowDefinition", request.WorkflowDefinitionId);

        definition.Disable(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
