using ERP.SharedKernel.Exceptions;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;

namespace ERP.Modules.Inventory.Application.Batches.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring LotCompanyGuard exactly.</summary>
public static class BatchCompanyGuard
{
    public static void EnsureBelongsToCompany(this BatchAggregate batch, Guid companyId)
    {
        if (batch.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Batch", batch.Id);
        }
    }
}
