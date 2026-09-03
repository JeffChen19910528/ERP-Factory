using ERP.SharedKernel.Exceptions;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring BinCompanyGuard exactly.</summary>
public static class WarehouseTaskCompanyGuard
{
    public static void EnsureBelongsToCompany(this WarehouseTaskAggregate task, Guid companyId)
    {
        if (task.CompanyId != companyId)
        {
            throw new EntityNotFoundException("WarehouseTask", task.Id);
        }
    }
}
