namespace ERP.Modules.Finance.Domain.Cash;

public interface ICashTransactionRepository
{
    Task<CashTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CashTransaction?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<CashTransaction?> GetTransferPairAsync(Guid transferGroupId, Guid excludeCashTransactionId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string transactionNumber, Guid? excludeCashTransactionId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CashTransaction>> GetUnreconciledPostedAsync(
        Guid companyId, Guid cashAccountId, DateOnly asOfDate, CancellationToken cancellationToken = default);

    Task<bool> HasOpenTransactionsAsync(Guid companyId, Guid cashAccountId, CancellationToken cancellationToken = default);

    void Add(CashTransaction cashTransaction);

    void Update(CashTransaction cashTransaction);
}
