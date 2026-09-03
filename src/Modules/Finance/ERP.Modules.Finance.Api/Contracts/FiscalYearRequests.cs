namespace ERP.Modules.Finance.Api.Contracts;

public sealed record OpenFiscalYearRequest(string Code, DateOnly StartDate, DateOnly EndDate, int PeriodCount = 12);
