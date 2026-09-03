namespace ERP.Modules.Finance.Domain.FiscalYears;

/// <summary>Open (default at generation) <-> Locked -> Closed, with Reopen available from Locked or Closed
/// back to Open (Business Rule 3, docs/specifications/usecases/finance/GeneralLedger.md) - a deliberately
/// separate, more sensitive permission than Close/Lock.</summary>
public enum FiscalPeriodStatus
{
    Open = 0,
    Locked = 1,
    Closed = 2
}
