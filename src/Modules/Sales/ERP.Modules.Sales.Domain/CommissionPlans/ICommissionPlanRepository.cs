using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CommissionPlans;

public interface ICommissionPlanRepository : IRepository<CommissionPlan, Guid>
{
    /// <summary>Every version of a CommissionPlan Code (Draft, Active, Inactive, Expired, Archived) -
    /// used by CreateCommissionPlanCommandHandler to enforce Code uniqueness on first creation, and by
    /// CreateNewCommissionPlanVersionCommandHandler/administrators to see the full version history.</summary>
    Task<IReadOnlyList<CommissionPlan>> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    /// <summary>Every currently-Active, Rule-Engine-linked CommissionPlan for a Company - the cheap local
    /// short-circuit DefaultCommissionResolver uses before paying for an HTTP round trip to Rule Engine,
    /// mirroring DefaultPromotionResolver's own HasEvaluableCandidate check.</summary>
    Task<IReadOnlyList<CommissionPlan>> GetActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
}
