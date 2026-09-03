using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.StartWorkflowInstance;

/// <summary>Submits a business document into approval. Business modules call this instead of implementing approval themselves.</summary>
public sealed record StartWorkflowInstanceCommand(Guid WorkflowDefinitionId, string TargetModule, string TargetEntityId)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Start";
    public string? EntityId => null;
}

public sealed class StartWorkflowInstanceCommandValidator : AbstractValidator<StartWorkflowInstanceCommand>
{
    public StartWorkflowInstanceCommandValidator()
    {
        RuleFor(x => x.WorkflowDefinitionId).NotEmpty();
        RuleFor(x => x.TargetModule).NotEmpty();
        RuleFor(x => x.TargetEntityId).NotEmpty();
    }
}

public sealed class StartWorkflowInstanceCommandHandler(
    IWorkflowDefinitionRepository definitionRepository,
    IWorkflowInstanceRepository instanceRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<StartWorkflowInstanceCommand, Guid>
{
    public async Task<Guid> Handle(StartWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var definition = await definitionRepository.GetByIdAsync(request.WorkflowDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowDefinition", request.WorkflowDefinitionId);

        if (definition.Status != WorkflowDefinitionStatus.Active)
        {
            throw new DomainException("WORKFLOW_DEFINITION_DISABLED", "This workflow definition is disabled.");
        }

        var instance = WorkflowInstance.Create(
            currentUser.TenantId, definition.Id, request.TargetModule, request.TargetEntityId, definition.MaxLevel(), currentUser.UserId);

        instance.Submit(currentUser.UserId);

        instanceRepository.Add(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return instance.Id;
    }
}
