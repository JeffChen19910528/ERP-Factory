using Microsoft.EntityFrameworkCore;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CashTransactionRepository(FinanceDbContext dbContext) : EfRepository<CashTransactionAggregate, Guid>(dbContext), ICashTransactionRepository
{
    public async Task<CashTransactionAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.CashTransactions.FirstOrDefaultAsync(t => t.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<CashTransactionAggregate?> GetTransferPairAsync(
        Guid transferGroupId, Guid excludeCashTransactionId, CancellationToken cancellationToken = default) =>
        await dbContext.CashTransactions.FirstOrDefaultAsync(
            t => t.TransferGroupId == transferGroupId && t.Id != excludeCashTransactionId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string transactionNumber, Guid? excludeCashTransactionId = null, CancellationToken cancellationToken = default) =>
        await dbContext.CashTransactions.AnyAsync(
            t => t.CompanyId == companyId && t.TransactionNumber == transactionNumber
                && (excludeCashTransactionId == null || t.Id != excludeCashTransactionId),
            cancellationToken);

    public async Task<IReadOnlyList<CashTransactionAggregate>> GetUnreconciledPostedAsync(
        Guid companyId, Guid cashAccountId, DateOnly asOfDate, CancellationToken cancellationToken = default) =>
        await dbContext.CashTransactions
            .Where(
                t => t.CompanyId == companyId && t.CashAccountId == cashAccountId && t.Status == CashTransactionStatus.Posted
                    && t.CashReconciliationId == null && t.TransactionDate <= asOfDate)
            .ToListAsync(cancellationToken);

    public async Task<bool> HasOpenTransactionsAsync(Guid companyId, Guid cashAccountId, CancellationToken cancellationToken = default) =>
        await dbContext.CashTransactions.AnyAsync(
            t => t.CompanyId == companyId && t.CashAccountId == cashAccountId
                && (t.Status == CashTransactionStatus.Draft || t.Status == CashTransactionStatus.PendingApproval),
            cancellationToken);

}
