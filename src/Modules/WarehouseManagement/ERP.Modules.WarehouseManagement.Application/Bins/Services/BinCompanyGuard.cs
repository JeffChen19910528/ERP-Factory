using ERP.SharedKernel.Exceptions;
using BinAggregate = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring every prior Inventory/Purchase document's own
/// CompanyGuard.</summary>
public static class BinCompanyGuard
{
    public static void EnsureBelongsToCompany(this BinAggregate bin, Guid companyId)
    {
        if (bin.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Bin", bin.Id);
        }
    }
}
