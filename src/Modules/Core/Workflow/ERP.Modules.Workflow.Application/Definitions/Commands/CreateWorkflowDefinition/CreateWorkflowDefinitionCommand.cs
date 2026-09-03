using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Definitions.Commands.CreateWorkflowDefinition;

public sealed record CreateWorkflowDefinitionCommand(string Code, string Name, WorkflowType Type, string TargetModule)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateWorkflowDefinitionCommandValidator : AbstractValidator<CreateWorkflowDefinitionCommand>
{
    public CreateWorkflowDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TargetModule).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class CreateWorkflowDefinitionCommandHandler(
    IWorkflowDefinitionRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateWorkflowDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateWorkflowDefinitionCommand request, CancellationToken cancellationToken)
    {
        if (await repository.CodeExistsAsync(currentUser.TenantId, request.Code, cancellationToken))
        {
            throw new DomainException("WORKFLOW_CODE_TAKEN", $"Workflow code '{request.Code}' already exists.");
        }

        var definition = WorkflowDefinition.Create(
            currentUser.TenantId, request.Code, request.Name, request.Type, request.TargetModule, currentUser.UserId);

        repository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}
