using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Commands.SubmitRevaluationRun;

/// <summary>Starts a Workflow approval instance, documentType = "RevaluationRunApproval", targetModule =
/// "Finance.RevaluationRun" (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Lifecycle -
/// "Submit a Run"). Mirrors SubmitDepreciationRunCommand exactly.</summary>
public sealed record SubmitRevaluationRunCommand(Guid RevaluationRunId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "RevaluationRun";
    public string Action => "Submit";
    public string? EntityId => RevaluationRunId.ToString();
}

public sealed class SubmitRevaluationRunCommandValidator : AbstractValidator<SubmitRevaluationRunCommand>
{
    public SubmitRevaluationRunCommandValidator() => RuleFor(x => x.RevaluationRunId).NotEmpty();
}

public sealed class SubmitRevaluationRunCommandHandler(
    IRevaluationRunRepository runRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitRevaluationRunCommand>
{
    private const string DocumentType = "RevaluationRunApproval";
    private const string TargetModule = "Finance.RevaluationRun";

    public async Task Handle(SubmitRevaluationRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var run = await runRepository.GetByIdAsync(request.RevaluationRunId, cancellationToken)
            ?? throw new EntityNotFoundException("RevaluationRun", request.RevaluationRunId);
        run.EnsureBelongsToCompany(companyId);

        run.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, run.Id.ToString(), cancellationToken);
        run.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        runRepository.Update(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
