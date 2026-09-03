using ERP.SharedKernel.Exceptions;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.Application.Costing.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), mirroring
/// CostingPolicyCompanyGuard exactly.</summary>
public static class CostAdjustmentCompanyGuard
{
    public static void EnsureBelongsToCompany(this CostAdjustmentAggregate adjustment, Guid companyId)
    {
        if (adjustment.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CostAdjustment", adjustment.Id);
        }
    }
}
