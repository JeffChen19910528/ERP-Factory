using ERP.SharedKernel.Exceptions;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;

namespace ERP.Modules.Inventory.Application.Serials.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring BatchCompanyGuard/LotCompanyGuard exactly.</summary>
public static class SerialCompanyGuard
{
    public static void EnsureBelongsToCompany(this SerialAggregate serial, Guid companyId)
    {
        if (serial.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Serial", serial.Id);
        }
    }
}
