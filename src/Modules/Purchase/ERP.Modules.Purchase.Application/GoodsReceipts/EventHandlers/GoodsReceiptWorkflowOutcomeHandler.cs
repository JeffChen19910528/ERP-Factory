using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.SharedKernel.Domain;
using MediatR;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Goods Receipts. On a final
/// Approved outcome, posts every line to Inventory (one IInventoryPostingService.PostReceiptAsync call per
/// GoodsReceiptLine, never per document - see the BA spec's "Inventory Posting" section for why) and only
/// then calls MarkReceived(); on a final Rejected outcome, calls Cancel() instead, since this feature has
/// no separate Approved/Rejected status pair. If any posting call throws, the exception propagates and no
/// status change is persisted - the lines that already posted remain posted in Inventory (idempotent by
/// their own ReferenceId), so a later retry of this same outcome only re-attempts the line that failed.
/// This is the only place MarkReceived()/Cancel() are invoked from a workflow outcome - there is no direct
/// "mark Received" API endpoint.
/// </summary>
public sealed class GoodsReceiptWorkflowOutcomeHandler(
    IGoodsReceiptRepository goodsReceiptRepository, IInventoryPostingService inventoryPostingService, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Purchase.GoodsReceipt";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var receipt = await goodsReceiptRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (receipt is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            foreach (var line in receipt.Lines)
            {
                await inventoryPostingService.PostReceiptAsync(
                    new PostGoodsReceiptLineRequest(
                        line.ProductId, line.WarehouseId, line.Quantity, line.LotNumber, line.BatchNumber,
                        receipt.ReceiptDate, line.Id, line.Remark),
                    cancellationToken);
            }

            receipt.MarkReceived(SystemActorId);
        }
        else
        {
            receipt.Cancel(SystemActorId);
        }

        goodsReceiptRepository.Update(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
