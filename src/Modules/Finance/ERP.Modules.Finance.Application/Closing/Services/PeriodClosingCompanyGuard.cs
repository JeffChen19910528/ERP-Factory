using ERP.SharedKernel.Exceptions;
using PeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;

namespace ERP.Modules.Finance.Application.Closing.Services;

public static class PeriodClosingCompanyGuard
{
    public static void EnsureBelongsToCompany(this PeriodClosingAggregate periodClosing, Guid companyId)
    {
        if (periodClosing.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PeriodClosing", periodClosing.Id);
        }
    }
}
