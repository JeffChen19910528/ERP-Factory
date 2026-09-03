using ERP.Modules.Finance.Application.FiscalYears.Dtos;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;

namespace ERP.Modules.Finance.Application.FiscalYears.Mapping;

public static class FiscalYearMapping
{
    public static FiscalYearDto ToDto(this FiscalYearAggregate fiscalYear) =>
        new(
            fiscalYear.Id, fiscalYear.Code, fiscalYear.StartDate, fiscalYear.EndDate, fiscalYear.Status.ToString(),
            fiscalYear.Periods
                .OrderBy(p => p.PeriodNumber)
                .Select(p => new FiscalPeriodDto(p.Id, p.PeriodNumber, p.StartDate, p.EndDate, p.Status.ToString()))
                .ToList());
}
