namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// A pure, stateless, deterministic function per Method (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Calculation Engine) - zero MediatR/EF Core/repository dependency, callable
/// identically from a Preview, a real Run, and a unit test with no test infrastructure.
///
/// DEVIATION FROM THE SPEC'S OWN FOLDER LAYOUT: the spec places this class under
/// ERP.Modules.Finance.Application/Depreciation/Services/, and DepreciationSchedule.Create's own period-
/// generation loop is documented as calling it directly. In this codebase's actual project references,
/// ERP.Modules.Finance.Domain has no ProjectReference to ERP.Modules.Finance.Application (Application
/// references Domain, never the reverse - the same Clean Architecture boundary every prior Finance sprint's
/// Domain layer already respects). Since this service has zero repository/EF/MediatR dependency regardless
/// of which project hosts it, and DepreciationSchedule.Create must call it directly per the spec's own
/// instruction, it is hosted here in Domain instead - Application code can and does call it identically
/// (it is a public static class, referenced the same way from either layer). No behavior, signature, or
/// testability guarantee changes; only the assembly it physically lives in differs from the spec's literal
/// folder path.
/// </summary>
public static class DepreciationCalculationService
{
    private const int MonthsPerYear = 12;

    public static int MonthsPerPeriod(DepreciationFrequency frequency) => frequency switch
    {
        DepreciationFrequency.Monthly => 1,
        DepreciationFrequency.Quarterly => 3,
        DepreciationFrequency.Annually => 12,
        _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unsupported Depreciation Frequency.")
    };

    /// <summary>TotalPeriods = UsefulLifeMonths / MonthsPerPeriod(Frequency), rounded up so a partial trailing
    /// period is still generated (its own amount is capped/plugged by the caller's generation loop).</summary>
    public static int TotalPeriods(int usefulLifeMonths, DepreciationFrequency frequency)
    {
        var monthsPerPeriod = MonthsPerPeriod(frequency);
        return (int)Math.Ceiling(usefulLifeMonths / (double)monthsPerPeriod);
    }

    /// <summary>Rounded to 2 decimal places, MidpointRounding.AwayFromZero (Calculation Engine, Rounding).</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    /// <summary>(DepreciableBase - ResidualValue) / TotalPeriods, flat every period.</summary>
    public static decimal StraightLineAmount(decimal depreciableBase, decimal residualValue, int totalPeriods)
    {
        if (totalPeriods <= 0)
        {
            return 0m;
        }

        return Round((depreciableBase - residualValue) / totalPeriods);
    }

    /// <summary>Double Declining Balance's fixed rate: 2 / UsefulLifeYears.</summary>
    public static decimal DoubleDecliningRate(int usefulLifeMonths)
    {
        var usefulLifeYears = usefulLifeMonths / (decimal)MonthsPerYear;
        return usefulLifeYears <= 0 ? 0m : 2m / usefulLifeYears;
    }

    /// <summary>NetBookValueAtPeriodStart x DepreciationRate (an annual percentage, prorated by Frequency),
    /// capped so cumulative AccumulatedDepreciation never exceeds remainingDepreciableAmount (Declining
    /// Balance / Double Declining Balance both call this - DDB only differs in which rate is supplied).</summary>
    public static decimal DecliningBalanceAmount(
        decimal netBookValueAtPeriodStart, decimal annualDepreciationRate, DepreciationFrequency frequency, decimal remainingDepreciableAmount)
    {
        var periodRate = annualDepreciationRate / MonthsPerYear * MonthsPerPeriod(frequency);
        var raw = netBookValueAtPeriodStart * periodRate;
        var capped = Math.Clamp(raw, 0m, Math.Max(remainingDepreciableAmount, 0m));
        return Round(capped);
    }

    /// <summary>(DepreciableBase - ResidualValue) x (ActualUnitsProduced / TotalProductionUnits), capped so
    /// AccumulatedDepreciation never exceeds remainingDepreciableAmount.</summary>
    public static decimal UnitsOfProductionAmount(
        decimal depreciableBase, decimal residualValue, decimal actualUnitsProduced, decimal totalProductionUnits, decimal remainingDepreciableAmount)
    {
        if (totalProductionUnits <= 0)
        {
            return 0m;
        }

        var raw = (depreciableBase - residualValue) * (actualUnitsProduced / totalProductionUnits);
        var capped = Math.Clamp(raw, 0m, Math.Max(remainingDepreciableAmount, 0m));
        return Round(capped);
    }
}
