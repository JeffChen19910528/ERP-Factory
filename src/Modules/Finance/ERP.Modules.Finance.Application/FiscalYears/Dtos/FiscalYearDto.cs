namespace ERP.Modules.Finance.Application.FiscalYears.Dtos;

public sealed record FiscalPeriodDto(Guid Id, int PeriodNumber, DateOnly StartDate, DateOnly EndDate, string Status);

public sealed record FiscalYearDto(
    Guid Id, string Code, DateOnly StartDate, DateOnly EndDate, string Status, IReadOnlyList<FiscalPeriodDto> Periods);
