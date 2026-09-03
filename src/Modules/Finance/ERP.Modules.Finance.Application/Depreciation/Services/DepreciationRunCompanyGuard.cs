using ERP.SharedKernel.Exceptions;
using DepreciationRunAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;

namespace ERP.Modules.Finance.Application.Depreciation.Services;

public static class DepreciationRunCompanyGuard
{
    public static void EnsureBelongsToCompany(this DepreciationRunAggregate run, Guid companyId)
    {
        if (run.CompanyId != companyId)
        {
            throw new EntityNotFoundException("DepreciationRun", run.Id);
        }
    }
}
