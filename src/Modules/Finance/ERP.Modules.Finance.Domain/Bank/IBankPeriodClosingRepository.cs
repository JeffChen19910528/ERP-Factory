namespace ERP.Modules.Finance.Domain.Bank;

public interface IBankPeriodClosingRepository
{
    Task<BankPeriodClosing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid companyId, Guid bankAccountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(BankPeriodClosing bankPeriodClosing);
}
