namespace ERP.Modules.Finance.Domain.Bank;

public interface IBankReconciliationRepository
{
    Task<BankReconciliation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankReconciliation?> GetLatestCompletedAsync(Guid companyId, Guid bankAccountId, CancellationToken cancellationToken = default);

    void Add(BankReconciliation bankReconciliation);

    void Update(BankReconciliation bankReconciliation);
}
