namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>One shared enum for both <see cref="PeriodClosing"/> and <see cref="YearEndClosing"/> attempt
/// kinds - mirrors <c>SupplierNote</c>'s own "one aggregate + Type enum" precedent rather than four
/// near-duplicate aggregates (docs/specifications/usecases/finance/FinancialClosing.md, Domain Model).
/// PeriodClose/PeriodReopen are used only by <see cref="PeriodClosing"/>; YearClose/YearReopen only by
/// <see cref="YearEndClosing"/> - each aggregate's own Submit guards enforce this partition.</summary>
public enum ClosingType
{
    PeriodClose = 0,
    PeriodReopen = 1,
    YearClose = 2,
    YearReopen = 3
}
