using ERP.SharedKernel.Exceptions;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;

namespace ERP.Modules.Inventory.Application.Costing.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), mirroring
/// LotCompanyGuard/BatchCompanyGuard/SerialCompanyGuard exactly.</summary>
public static class CostingPolicyCompanyGuard
{
    public static void EnsureBelongsToCompany(this CostingPolicyAggregate policy, Guid companyId)
    {
        if (policy.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CostingPolicy", policy.Id);
        }
    }
}
