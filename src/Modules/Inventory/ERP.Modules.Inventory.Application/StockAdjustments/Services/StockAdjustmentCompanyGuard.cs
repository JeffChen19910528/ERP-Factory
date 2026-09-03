using ERP.SharedKernel.Exceptions;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring CycleCountPlanCompanyGuard exactly (the lesson carried
/// forward from the Phase 4.1 Purchase Security Hotfix).</summary>
public static class StockAdjustmentCompanyGuard
{
    public static void EnsureBelongsToCompany(this StockAdjustmentAggregate adjustment, Guid companyId)
    {
        if (adjustment.CompanyId != companyId)
        {
            throw new EntityNotFoundException("StockAdjustment", adjustment.Id);
        }
    }
}
