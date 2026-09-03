namespace ERP.Modules.Finance.Domain.Cash;

public interface ICashPeriodClosingRepository
{
    Task<CashPeriodClosing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid companyId, Guid cashAccountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(CashPeriodClosing cashPeriodClosing);
}
