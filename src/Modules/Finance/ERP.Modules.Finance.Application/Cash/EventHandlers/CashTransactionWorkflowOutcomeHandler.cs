using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;

namespace ERP.Modules.Finance.Application.Cash.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Cash Transactions - mirrors
/// VoucherWorkflowOutcomeHandler exactly. This is the only place a manually-Submitted Cash Transaction's
/// Post()/Reject() are called from (docs/specifications/usecases/finance/CashManagement.md, Business Rule
/// 5). System-generated Cash Transactions (from AP Payment/AR Collection) never reach here - they are
/// Posted directly by CashPostingService at creation time, skipping Workflow entirely.
/// </summary>
public sealed class CashTransactionWorkflowOutcomeHandler(
    ICashTransactionRepository cashTransactionRepository, ICashAccountRepository cashAccountRepository, CashPostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.CashTransaction";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var transaction = await cashTransactionRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (transaction is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var cashAccount = await cashAccountRepository.GetByIdAsync(transaction.CashAccountId, cancellationToken)
                ?? throw new DomainException("CASH_ACCOUNT_NOT_FOUND", "The Cash Account for this Cash Transaction could not be reloaded.");

            var (debitAccountId, creditAccountId) = transaction.IsIncrease
                ? (cashAccount.LinkedGlAccountId, transaction.CounterpartAccountId)
                : (transaction.CounterpartAccountId, cashAccount.LinkedGlAccountId);

            var voucherId = await postingService.PostTwoLineVoucherAsync(
                transaction.TransactionNumber, VoucherType.Journal, transaction.FiscalPeriodId, transaction.TransactionDate,
                transaction.Description, debitAccountId, creditAccountId, transaction.Amount, SystemActorId, cancellationToken);

            transaction.Post(voucherId, SystemActorId);
            cashTransactionRepository.Update(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            transaction.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
            cashTransactionRepository.Update(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
