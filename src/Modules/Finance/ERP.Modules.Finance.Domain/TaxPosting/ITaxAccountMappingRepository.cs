namespace ERP.Modules.Finance.Domain.TaxPosting;

public interface ITaxAccountMappingRepository
{
    Task<TaxAccountMapping?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaxAccountMapping?> GetActiveAsync(
        Guid companyId, Guid taxProfileId, TaxDirection direction, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid companyId, Guid taxProfileId, TaxDirection direction, Guid? excludeId = null, CancellationToken cancellationToken = default);

    void Add(TaxAccountMapping mapping);

    void Update(TaxAccountMapping mapping);
}
