using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Bank Transactions - mirrors
/// CashTransactionWorkflowOutcomeHandler exactly. This is the only place a manually-Submitted Bank
/// Transaction's Post()/Reject() are called from (docs/specifications/usecases/finance/BankManagement.md,
/// Business Rule 4). Transfer/reversal/reconciliation-adjustment Bank Transactions never reach here - they
/// are Posted directly by BankPostingService at creation time, skipping Workflow entirely.
/// </summary>
public sealed class BankTransactionWorkflowOutcomeHandler(
    IBankTransactionRepository bankTransactionRepository, IBankAccountRepository bankAccountRepository, BankPostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.BankTransaction";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var transaction = await bankTransactionRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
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

            var bankAccount = await bankAccountRepository.GetByIdAsync(transaction.BankAccountId, cancellationToken)
                ?? throw new DomainException("BANK_ACCOUNT_NOT_FOUND", "The Bank Account for this Bank Transaction could not be reloaded.");

            var (debitAccountId, creditAccountId) = transaction.IsIncrease
                ? (bankAccount.LinkedGlAccountId, transaction.CounterpartAccountId)
                : (transaction.CounterpartAccountId, bankAccount.LinkedGlAccountId);

            var voucherId = await postingService.PostTwoLineVoucherAsync(
                transaction.TransactionNumber, VoucherType.Journal, transaction.FiscalPeriodId, transaction.TransactionDate,
                transaction.Description, debitAccountId, creditAccountId, transaction.Amount, SystemActorId, cancellationToken);

            transaction.Post(voucherId, SystemActorId);
            bankTransactionRepository.Update(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            transaction.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
            bankTransactionRepository.Update(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
