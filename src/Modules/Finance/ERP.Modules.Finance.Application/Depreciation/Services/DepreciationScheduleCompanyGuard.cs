using ERP.SharedKernel.Exceptions;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;

namespace ERP.Modules.Finance.Application.Depreciation.Services;

public static class DepreciationScheduleCompanyGuard
{
    public static void EnsureBelongsToCompany(this DepreciationScheduleAggregate schedule, Guid companyId)
    {
        if (schedule.CompanyId != companyId)
        {
            throw new EntityNotFoundException("DepreciationSchedule", schedule.Id);
        }
    }
}
