namespace ERP.Modules.Finance.Domain.TaxPosting;

public interface ITaxSettlementRepository
{
    Task<TaxSettlement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(Guid companyId, string settlementNumber, CancellationToken cancellationToken = default);

    /// <summary>The most recent Settlement for this (Company, Fiscal Period, Tax Profile) - backs the Tax
    /// Settlement Status read (Reporting Requirements).</summary>
    Task<TaxSettlement?> GetLatestByPeriodAndProfileAsync(
        Guid companyId, Guid fiscalPeriodId, Guid taxProfileId, CancellationToken cancellationToken = default);

    void Add(TaxSettlement settlement);

    void Update(TaxSettlement settlement);
}
