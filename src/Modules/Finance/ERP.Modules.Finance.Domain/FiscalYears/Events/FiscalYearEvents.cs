using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FiscalYears.Events;

public sealed record FiscalYearOpened(Guid FiscalYearId, Guid TenantId, Guid CompanyId, string Code, int PeriodCount) : DomainEvent;

public sealed record FiscalYearClosingPrepared(Guid FiscalYearId) : DomainEvent;

public sealed record FiscalPeriodClosed(Guid FiscalYearId, Guid FiscalPeriodId) : DomainEvent;

public sealed record FiscalPeriodLocked(Guid FiscalYearId, Guid FiscalPeriodId) : DomainEvent;

public sealed record FiscalPeriodReopened(Guid FiscalYearId, Guid FiscalPeriodId) : DomainEvent;

/// <summary>Raised by FiscalYear.CompleteYearEndClosing - added by the Financial Closing sprint
/// (docs/specifications/usecases/finance/FinancialClosing.md, Integration Points).</summary>
public sealed record FiscalYearClosed(Guid FiscalYearId) : DomainEvent;

/// <summary>Raised by FiscalYear.ReopenYear - added by the Financial Closing sprint. Every FiscalPeriod's own
/// Status is left untouched (Business Rule 7).</summary>
public sealed record FiscalYearReopened(Guid FiscalYearId) : DomainEvent;
