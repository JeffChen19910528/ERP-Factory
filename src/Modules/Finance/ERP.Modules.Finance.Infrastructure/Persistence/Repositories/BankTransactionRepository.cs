using Microsoft.EntityFrameworkCore;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class BankTransactionRepository(FinanceDbContext dbContext)
    : EfRepository<BankTransactionAggregate, Guid>(dbContext), IBankTransactionRepository
{
    public async Task<BankTransactionAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.BankTransactions.FirstOrDefaultAsync(t => t.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<BankTransactionAggregate?> GetTransferPairAsync(
        Guid transferGroupId, Guid excludeBankTransactionId, CancellationToken cancellationToken = default) =>
        await dbContext.BankTransactions.FirstOrDefaultAsync(
            t => t.TransferGroupId == transferGroupId && t.Id != excludeBankTransactionId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string transactionNumber, Guid? excludeBankTransactionId = null, CancellationToken cancellationToken = default) =>
        await dbContext.BankTransactions.AnyAsync(
            t => t.CompanyId == companyId && t.TransactionNumber == transactionNumber
                && (excludeBankTransactionId == null || t.Id != excludeBankTransactionId),
            cancellationToken);

    public async Task<IReadOnlyList<BankTransactionAggregate>> GetUnreconciledPostedAsync(
        Guid companyId, Guid bankAccountId, DateOnly asOfDate, CancellationToken cancellationToken = default) =>
        await dbContext.BankTransactions
            .Where(
                t => t.CompanyId == companyId && t.BankAccountId == bankAccountId && t.Status == BankTransactionStatus.Posted
                    && t.BankStatementLineId == null && t.TransactionDate <= asOfDate)
            .ToListAsync(cancellationToken);

    public async Task<bool> HasOpenTransactionsAsync(Guid companyId, Guid bankAccountId, CancellationToken cancellationToken = default) =>
        await dbContext.BankTransactions.AnyAsync(
            t => t.CompanyId == companyId && t.BankAccountId == bankAccountId
                && (t.Status == BankTransactionStatus.Draft || t.Status == BankTransactionStatus.PendingApproval),
            cancellationToken);
}
