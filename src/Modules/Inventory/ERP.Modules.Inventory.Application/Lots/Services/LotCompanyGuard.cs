using ERP.SharedKernel.Exceptions;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;

namespace ERP.Modules.Inventory.Application.Lots.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring StockTransferCompanyGuard/StockAdjustmentCompanyGuard/
/// CycleCountPlanCompanyGuard exactly.</summary>
public static class LotCompanyGuard
{
    public static void EnsureBelongsToCompany(this LotAggregate lot, Guid companyId)
    {
        if (lot.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Lot", lot.Id);
        }
    }
}
