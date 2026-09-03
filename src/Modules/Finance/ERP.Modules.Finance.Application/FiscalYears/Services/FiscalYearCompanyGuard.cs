using ERP.SharedKernel.Exceptions;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;

namespace ERP.Modules.Finance.Application.FiscalYears.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), mirroring
/// AccountCompanyGuard exactly.</summary>
public static class FiscalYearCompanyGuard
{
    public static void EnsureBelongsToCompany(this FiscalYearAggregate fiscalYear, Guid companyId)
    {
        if (fiscalYear.CompanyId != companyId)
        {
            throw new EntityNotFoundException("FiscalYear", fiscalYear.Id);
        }
    }
}
