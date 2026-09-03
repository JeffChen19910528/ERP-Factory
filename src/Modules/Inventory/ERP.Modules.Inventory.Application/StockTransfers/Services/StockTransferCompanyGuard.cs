using ERP.SharedKernel.Exceptions;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;

namespace ERP.Modules.Inventory.Application.StockTransfers.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring StockAdjustmentCompanyGuard/CycleCountPlanCompanyGuard
/// exactly.</summary>
public static class StockTransferCompanyGuard
{
    public static void EnsureBelongsToCompany(this StockTransferAggregate transfer, Guid companyId)
    {
        if (transfer.CompanyId != companyId)
        {
            throw new EntityNotFoundException("StockTransfer", transfer.Id);
        }
    }
}
