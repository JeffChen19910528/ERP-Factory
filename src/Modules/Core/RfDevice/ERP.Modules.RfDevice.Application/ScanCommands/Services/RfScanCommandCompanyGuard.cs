using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Services;

public static class RfScanCommandCompanyGuard
{
    public static void EnsureBelongsToCompany(this RfScanCommand command, Guid companyId)
    {
        if (command.CompanyId != companyId)
        {
            throw new EntityNotFoundException("RfScanCommand", command.Id);
        }
    }
}
