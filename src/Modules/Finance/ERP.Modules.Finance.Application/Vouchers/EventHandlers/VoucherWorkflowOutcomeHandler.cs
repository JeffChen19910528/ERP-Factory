using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.Application.Vouchers.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Vouchers - mirrors
/// PurchaseOrderWorkflowOutcomeHandler exactly. This is the only place Voucher.Post()/Reject() are called
/// from - there is no public Post/Approve/Reject API endpoint on Voucher itself (docs/specifications/
/// usecases/finance/Voucher.md, Business Rule 5).
/// </summary>
public sealed class VoucherWorkflowOutcomeHandler(
    IVoucherRepository voucherRepository, VoucherPostingService postingService, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.Voucher";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var voucher = await voucherRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (voucher is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            await postingService.PostAsync(voucher, SystemActorId, cancellationToken);
        }
        else
        {
            voucher.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
            voucherRepository.Update(voucher);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
