namespace ERP.Modules.Finance.Domain.Bank;

public interface IBankTransactionRepository
{
    Task<BankTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankTransaction?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<BankTransaction?> GetTransferPairAsync(Guid transferGroupId, Guid excludeBankTransactionId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string transactionNumber, Guid? excludeBankTransactionId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankTransaction>> GetUnreconciledPostedAsync(
        Guid companyId, Guid bankAccountId, DateOnly asOfDate, CancellationToken cancellationToken = default);

    Task<bool> HasOpenTransactionsAsync(Guid companyId, Guid bankAccountId, CancellationToken cancellationToken = default);

    void Add(BankTransaction bankTransaction);

    void Update(BankTransaction bankTransaction);
}
