namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Active -> FullyDepreciated (terminal) / Suspended (reversible, Disposal/Retirement) / Superseded
/// (terminal, via Reversal) - docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle.</summary>
public enum DepreciationScheduleStatus
{
    Active = 0,
    FullyDepreciated = 1,
    Superseded = 2,
    Suspended = 3
}
