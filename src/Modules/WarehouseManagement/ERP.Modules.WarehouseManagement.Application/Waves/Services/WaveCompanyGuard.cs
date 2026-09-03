using ERP.Modules.WarehouseManagement.Domain.Waves;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Services;

public static class WaveCompanyGuard
{
    public static void EnsureBelongsToCompany(this Wave wave, Guid companyId)
    {
        if (wave.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Wave", wave.Id);
        }
    }
}
