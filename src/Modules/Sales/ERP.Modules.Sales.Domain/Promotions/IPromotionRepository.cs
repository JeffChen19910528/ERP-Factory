using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Promotions;

public interface IPromotionRepository : IRepository<Promotion, Guid>
{
    /// <summary>Every version of a Promotion Code (Draft, Active, Inactive, Expired, Archived) - used by
    /// CreatePromotionCommandHandler to enforce Code uniqueness on first creation, and by
    /// CreateNewPromotionVersionCommandHandler/administrators to see the full version history for a Code.</summary>
    Task<IReadOnlyList<Promotion>> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    /// <summary>Every currently-Active, Rule-Engine-linked Promotion for a Company - the cheap local
    /// short-circuit DefaultPromotionResolver uses before paying for an HTTP round trip to Rule Engine,
    /// mirroring DefaultCustomerPricingResolver's own HasEvaluableCandidate check.</summary>
    Task<IReadOnlyList<Promotion>> GetActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
}
