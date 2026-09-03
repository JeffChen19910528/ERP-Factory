namespace ERP.Modules.Finance.Domain.TaxPosting;

public interface ITaxPostingRepository
{
    Task<TaxPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaxPosting?> GetPostedByIdempotencyKeyAsync(Guid companyId, string idempotencyKey, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string postingNumber, CancellationToken cancellationToken = default);

    /// <summary>Every idempotency key currently claimed by a Posted TaxPosting in this Company - backs the
    /// Preview/Post application-layer pre-check that turns an already-posted source transaction into a clean
    /// short-circuit instead of a raw unique-index violation. The index itself remains the backstop for the
    /// concurrent case this check cannot cover.</summary>
    Task<IReadOnlyList<string>> GetClaimedIdempotencyKeysAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Posted TaxPostings for one Company/FiscalPeriod/TaxProfile not yet assigned to a Settlement -
    /// the eligible set for a new TaxSettlement.</summary>
    Task<IReadOnlyList<TaxPosting>> GetUnsettledPostedAsync(
        Guid companyId, Guid fiscalPeriodId, Guid taxProfileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaxPosting>> GetBySettlementIdAsync(Guid taxSettlementId, CancellationToken cancellationToken = default);

    void Add(TaxPosting taxPosting);

    void Update(TaxPosting taxPosting);
}
