namespace ERP.Modules.Finance.Domain.Cash;

public interface ICashReconciliationRepository
{
    Task<CashReconciliation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CashReconciliation?> GetLatestCompletedAsync(Guid companyId, Guid cashAccountId, CancellationToken cancellationToken = default);

    void Add(CashReconciliation cashReconciliation);

    void Update(CashReconciliation cashReconciliation);
}
