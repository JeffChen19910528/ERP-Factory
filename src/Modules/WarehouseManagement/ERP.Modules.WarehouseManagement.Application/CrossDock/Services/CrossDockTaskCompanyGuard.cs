using ERP.Modules.WarehouseManagement.Domain.CrossDock;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Services;

public static class CrossDockTaskCompanyGuard
{
    public static void EnsureBelongsToCompany(this CrossDockTask task, Guid companyId)
    {
        if (task.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CrossDockTask", task.Id);
        }
    }
}
