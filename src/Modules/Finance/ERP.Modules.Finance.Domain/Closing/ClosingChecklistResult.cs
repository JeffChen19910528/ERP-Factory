namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>Passed/Failed/NotApplicable (docs/specifications/usecases/finance/FinancialClosing.md, Domain
/// Model) - a feature not yet built (e.g. Exchange Difference/Tax Posting) is NotApplicable, never silently
/// Passed.</summary>
public enum ClosingChecklistResult
{
    Passed = 0,
    Failed = 1,
    NotApplicable = 2
}
