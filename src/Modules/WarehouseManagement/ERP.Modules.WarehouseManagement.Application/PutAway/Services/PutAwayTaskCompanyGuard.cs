using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Services;

public static class PutAwayTaskCompanyGuard
{
    public static void EnsureBelongsToCompany(this PutAwayTask task, Guid companyId)
    {
        if (task.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PutAwayTask", task.Id);
        }
    }
}
