using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;

/// <summary>Starts a Workflow approval instance, documentType = "Finance.DepreciationRun", mirroring Fixed
/// Asset Capitalization's own Submit shape (docs/specifications/usecases/finance/DepreciationManagement.md,
/// Lifecycle - "Submit a Run").</summary>
public sealed record SubmitDepreciationRunCommand(Guid DepreciationRunId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationRun";
    public string Action => "Submit";
    public string? EntityId => DepreciationRunId.ToString();
}

public sealed class SubmitDepreciationRunCommandValidator : AbstractValidator<SubmitDepreciationRunCommand>
{
    public SubmitDepreciationRunCommandValidator() => RuleFor(x => x.DepreciationRunId).NotEmpty();
}

public sealed class SubmitDepreciationRunCommandHandler(
    IDepreciationRunRepository runRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitDepreciationRunCommand>
{
    private const string DocumentType = "DepreciationRunApproval";
    private const string TargetModule = "Finance.DepreciationRun";

    public async Task Handle(SubmitDepreciationRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var run = await runRepository.GetByIdAsync(request.DepreciationRunId, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationRun", request.DepreciationRunId);
        run.EnsureBelongsToCompany(companyId);

        run.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, run.Id.ToString(), cancellationToken);
        run.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        runRepository.Update(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
