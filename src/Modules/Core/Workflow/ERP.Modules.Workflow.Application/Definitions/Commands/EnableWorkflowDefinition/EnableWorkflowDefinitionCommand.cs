using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Definitions.Commands.EnableWorkflowDefinition;

public sealed record EnableWorkflowDefinitionCommand(Guid WorkflowDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowDefinition";
    public string Action => "Enable";
    public string? EntityId => WorkflowDefinitionId.ToString();
}

public sealed class EnableWorkflowDefinitionCommandValidator : AbstractValidator<EnableWorkflowDefinitionCommand>
{
    public EnableWorkflowDefinitionCommandValidator() => RuleFor(x => x.WorkflowDefinitionId).NotEmpty();
}

public sealed class EnableWorkflowDefinitionCommandHandler(
    IWorkflowDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<EnableWorkflowDefinitionCommand>
{
    public async Task Handle(EnableWorkflowDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.WorkflowDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowDefinition", request.WorkflowDefinitionId);

        definition.Enable(currentUser.UserId);
        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
