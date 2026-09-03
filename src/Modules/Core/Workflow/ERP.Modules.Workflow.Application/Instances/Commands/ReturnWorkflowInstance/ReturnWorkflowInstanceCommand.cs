using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Commands.ReturnWorkflowInstance;

public sealed record ReturnWorkflowInstanceCommand(Guid WorkflowInstanceId, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Workflow";
    public string EntityName => "WorkflowInstance";
    public string Action => "Return";
    public string? EntityId => WorkflowInstanceId.ToString();
}

public sealed class ReturnWorkflowInstanceCommandValidator : AbstractValidator<ReturnWorkflowInstanceCommand>
{
    public ReturnWorkflowInstanceCommandValidator()
    {
        RuleFor(x => x.WorkflowInstanceId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public sealed class ReturnWorkflowInstanceCommandHandler(
    IWorkflowInstanceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReturnWorkflowInstanceCommand>
{
    public async Task Handle(ReturnWorkflowInstanceCommand request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        instance.Return(currentUser.UserId, request.Reason);
        repository.Update(instance);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
