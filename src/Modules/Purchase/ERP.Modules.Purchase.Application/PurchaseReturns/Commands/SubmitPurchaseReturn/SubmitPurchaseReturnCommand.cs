using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseReturns.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Commands.SubmitPurchaseReturn;

public sealed record SubmitPurchaseReturnCommand(Guid PurchaseReturnId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseReturn";
    public string Action => "Submit";
    public string? EntityId => PurchaseReturnId.ToString();
}

public sealed class SubmitPurchaseReturnCommandValidator : AbstractValidator<SubmitPurchaseReturnCommand>
{
    public SubmitPurchaseReturnCommandValidator() => RuleFor(x => x.PurchaseReturnId).NotEmpty();
}

/// <summary>Submitting a Purchase Return starts an approval instance in the Workflow module - this handler
/// never posts to Inventory or decides the outcome itself, mirroring SubmitGoodsReceiptCommandHandler
/// exactly.</summary>
public sealed class SubmitPurchaseReturnCommandHandler(
    IPurchaseReturnRepository purchaseReturnRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitPurchaseReturnCommand>
{
    private const string DocumentType = "PurchaseReturnApproval";
    private const string TargetModule = "Purchase.PurchaseReturn";

    public async Task Handle(SubmitPurchaseReturnCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseReturn = await purchaseReturnRepository.GetByIdAsync(request.PurchaseReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseReturn", request.PurchaseReturnId);

        purchaseReturn.EnsureBelongsToCompany(companyId);
        purchaseReturn.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, purchaseReturn.Id.ToString(), cancellationToken);
        purchaseReturn.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        purchaseReturnRepository.Update(purchaseReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
