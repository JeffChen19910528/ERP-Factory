using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Commands.SubmitStockAdjustment;

public sealed record SubmitStockAdjustmentCommand(Guid StockAdjustmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockAdjustment";
    public string Action => "Submit";
    public string? EntityId => StockAdjustmentId.ToString();
}

public sealed class SubmitStockAdjustmentCommandValidator : AbstractValidator<SubmitStockAdjustmentCommand>
{
    public SubmitStockAdjustmentCommandValidator() => RuleFor(x => x.StockAdjustmentId).NotEmpty();
}

/// <summary>
/// Submitting a Stock Adjustment starts an approval instance in the Workflow module - this handler never
/// decides approval itself. The resulting WorkflowInstanceId is attached to the request so
/// StockAdjustmentWorkflowOutcomeHandler can later match the Workflow module's ApprovalOutcomeAnnounced
/// notification back to this document.
/// </summary>
public sealed class SubmitStockAdjustmentCommandHandler(
    IStockAdjustmentRepository adjustmentRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitStockAdjustmentCommand>
{
    private const string DocumentType = "StockAdjustmentApproval";
    private const string TargetModule = "Inventory.StockAdjustment";

    public async Task Handle(SubmitStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var adjustment = await adjustmentRepository.GetByIdAsync(request.StockAdjustmentId, cancellationToken)
            ?? throw new EntityNotFoundException("StockAdjustment", request.StockAdjustmentId);

        adjustment.EnsureBelongsToCompany(companyId);
        adjustment.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, adjustment.Id.ToString(), cancellationToken);
        adjustment.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        adjustmentRepository.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
