using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseRequests.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Commands.SubmitPurchaseRequest;

public sealed record SubmitPurchaseRequestCommand(Guid PurchaseRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseRequest";
    public string Action => "Submit";
    public string? EntityId => PurchaseRequestId.ToString();
}

public sealed class SubmitPurchaseRequestCommandValidator : AbstractValidator<SubmitPurchaseRequestCommand>
{
    public SubmitPurchaseRequestCommandValidator() => RuleFor(x => x.PurchaseRequestId).NotEmpty();
}

/// <summary>
/// Submitting a Purchase Request starts an approval instance in the Workflow module - this handler never
/// decides approval itself. The resulting WorkflowInstanceId is attached to the Purchase Request so
/// PurchaseRequestWorkflowOutcomeHandler can later match the Workflow module's ApprovalOutcomeAnnounced
/// notification back to this document.
/// </summary>
public sealed class SubmitPurchaseRequestCommandHandler(
    PurchaseRequestRepository purchaseRequestRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitPurchaseRequestCommand>
{
    private const string DocumentType = "PurchaseRequestApproval";
    private const string TargetModule = "Purchase.PurchaseRequest";

    public async Task Handle(SubmitPurchaseRequestCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseRequest = await purchaseRequestRepository.GetByIdAsync(request.PurchaseRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseRequest", request.PurchaseRequestId);

        purchaseRequest.EnsureBelongsToCompany(companyId);
        purchaseRequest.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, purchaseRequest.Id.ToString(), cancellationToken);
        purchaseRequest.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        purchaseRequestRepository.Update(purchaseRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
