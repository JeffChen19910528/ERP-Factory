using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Services;

public static class PickListCompanyGuard
{
    public static void EnsureBelongsToCompany(this PickList pickList, Guid companyId)
    {
        if (pickList.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PickList", pickList.Id);
        }
    }
}
