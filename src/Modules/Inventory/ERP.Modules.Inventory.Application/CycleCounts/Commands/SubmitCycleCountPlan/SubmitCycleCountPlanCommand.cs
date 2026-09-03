using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.SubmitCycleCountPlan;

public sealed record SubmitCycleCountPlanCommand(Guid CycleCountPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "Submit";
    public string? EntityId => CycleCountPlanId.ToString();
}

public sealed class SubmitCycleCountPlanCommandValidator : AbstractValidator<SubmitCycleCountPlanCommand>
{
    public SubmitCycleCountPlanCommandValidator() => RuleFor(x => x.CycleCountPlanId).NotEmpty();
}

/// <summary>
/// Submitting a Cycle Count Plan starts an approval instance in the Workflow module - this handler never
/// decides approval itself. The resulting WorkflowInstanceId is attached to the Plan so
/// CycleCountWorkflowOutcomeHandler can later match the Workflow module's ApprovalOutcomeAnnounced
/// notification back to this document.
/// </summary>
public sealed class SubmitCycleCountPlanCommandHandler(
    ICycleCountPlanRepository planRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitCycleCountPlanCommand>
{
    private const string DocumentType = "CycleCountApproval";
    private const string TargetModule = "Inventory.CycleCount";

    public async Task Handle(SubmitCycleCountPlanCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);
        plan.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, plan.Id.ToString(), cancellationToken);
        plan.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
