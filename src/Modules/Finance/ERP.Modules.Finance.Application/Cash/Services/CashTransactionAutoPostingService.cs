using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Cash.Services;

/// <summary>
/// The only place AP's own RecordSupplierInvoicePayment / AR's own RecordCustomerInvoiceCollection create a
/// Cash Transaction (docs/specifications/usecases/finance/CashManagement.md, "AP Payment creates Cash
/// Payment" / "AR Collection creates Cash Receipt", Integration). Creates a Cash Transaction Draft and Posts
/// it immediately - skipping Submit/Workflow approval entirely, since the Supplier/Customer Invoice's own
/// approval already authorized the payment/collection (the same Draft-predecessor-allowed path
/// CashTransaction.Post already supports for this exact reason). AP/AR never call CashPostingService or
/// CreateVoucherCommand themselves - this service is the only caller.
/// </summary>
public sealed class CashTransactionAutoPostingService(
    ICashTransactionRepository cashTransactionRepository, ICashAccountRepository cashAccountRepository, CashPostingService postingService,
    IUnitOfWork unitOfWork)
{
    public async Task<Guid> PostAsync(
        Guid tenantId, Guid companyId, string transactionNumber, Guid cashAccountId, CashTransactionType transactionType, decimal amount,
        DateOnly transactionDate, Guid fiscalPeriodId, string description, Guid counterpartAccountId, string sourceReferenceType,
        Guid sourceReferenceId, Guid actorId, CancellationToken cancellationToken)
    {
        var cashAccount = await cashAccountRepository.GetByIdAsync(cashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", cashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.EnsurePostingAllowed();

        var isIncrease = transactionType == CashTransactionType.Receipt;

        var transaction = CashTransactionAggregate.Create(
            tenantId, companyId, transactionNumber, cashAccountId, transactionType, amount, transactionDate, fiscalPeriodId, description,
            counterpartAccountId, counterpartCashAccountId: null, transferGroupId: null, sourceReferenceType, sourceReferenceId, isIncrease,
            actorId);

        var (debitAccountId, creditAccountId) = isIncrease
            ? (cashAccount.LinkedGlAccountId, counterpartAccountId)
            : (counterpartAccountId, cashAccount.LinkedGlAccountId);

        var voucherId = await postingService.PostTwoLineVoucherAsync(
            transactionNumber, VoucherType.Journal, fiscalPeriodId, transactionDate, description, debitAccountId, creditAccountId, amount,
            actorId, cancellationToken);

        transaction.Post(voucherId, actorId);

        cashTransactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
