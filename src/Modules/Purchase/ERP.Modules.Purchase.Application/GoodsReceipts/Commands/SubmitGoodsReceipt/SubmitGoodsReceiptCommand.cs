using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Commands.SubmitGoodsReceipt;

public sealed record SubmitGoodsReceiptCommand(Guid GoodsReceiptId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "GoodsReceipt";
    public string Action => "Submit";
    public string? EntityId => GoodsReceiptId.ToString();
}

public sealed class SubmitGoodsReceiptCommandValidator : AbstractValidator<SubmitGoodsReceiptCommand>
{
    public SubmitGoodsReceiptCommandValidator() => RuleFor(x => x.GoodsReceiptId).NotEmpty();
}

/// <summary>
/// Submitting a Goods Receipt starts an approval instance in the Workflow module - this handler never
/// posts to Inventory or decides the outcome itself, mirroring SubmitPurchaseOrderCommandHandler exactly.
/// </summary>
public sealed class SubmitGoodsReceiptCommandHandler(
    IGoodsReceiptRepository goodsReceiptRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitGoodsReceiptCommand>
{
    private const string DocumentType = "GoodsReceiptApproval";
    private const string TargetModule = "Purchase.GoodsReceipt";

    public async Task Handle(SubmitGoodsReceiptCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);
        receipt.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, receipt.Id.ToString(), cancellationToken);
        receipt.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        goodsReceiptRepository.Update(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
