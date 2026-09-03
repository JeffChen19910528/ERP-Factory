using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RfDevice.Application.Sessions.Services;

public static class RfDeviceSessionCompanyGuard
{
    public static void EnsureBelongsToCompany(this RfDeviceSession session, Guid companyId)
    {
        if (session.CompanyId != companyId)
        {
            throw new EntityNotFoundException("RfDeviceSession", session.Id);
        }
    }
}
