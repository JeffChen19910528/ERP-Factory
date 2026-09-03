using ERP.SharedKernel.Exceptions;
using CycleCountPlanAggregate = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;

namespace ERP.Modules.Inventory.Application.CycleCounts.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden) so a
/// cross-company probe cannot distinguish "exists in another Company" from "does not exist". Applied from
/// this feature's first line of code, the lesson carried forward from the Phase 4.1 Purchase Security
/// Hotfix (see the Purchase Module Acceptance Review), not deferred to a later hotfix. Mirrors
/// PurchaseReturnCompanyGuard/GoodsReceiptCompanyGuard exactly.</summary>
public static class CycleCountPlanCompanyGuard
{
    public static void EnsureBelongsToCompany(this CycleCountPlanAggregate plan, Guid companyId)
    {
        if (plan.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CycleCountPlan", plan.Id);
        }
    }
}
