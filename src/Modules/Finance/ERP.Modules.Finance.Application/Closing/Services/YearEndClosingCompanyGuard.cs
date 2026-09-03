using ERP.SharedKernel.Exceptions;
using YearEndClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;

namespace ERP.Modules.Finance.Application.Closing.Services;

public static class YearEndClosingCompanyGuard
{
    public static void EnsureBelongsToCompany(this YearEndClosingAggregate yearEndClosing, Guid companyId)
    {
        if (yearEndClosing.CompanyId != companyId)
        {
            throw new EntityNotFoundException("YearEndClosing", yearEndClosing.Id);
        }
    }
}
