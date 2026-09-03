using ERP.SharedKernel.Exceptions;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.Application.Devices.Services;

public static class RfDeviceCompanyGuard
{
    public static void EnsureBelongsToCompany(this RfDeviceAggregate device, Guid companyId)
    {
        if (device.CompanyId != companyId)
        {
            throw new EntityNotFoundException("RfDevice", device.Id);
        }
    }
}
