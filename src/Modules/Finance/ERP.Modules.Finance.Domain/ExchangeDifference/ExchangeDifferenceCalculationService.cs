using ERP.Modules.Finance.Domain.Accounts;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.ExchangeDifference;

/// <summary>
/// A pure, stateless, deterministic calculation function set (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Calculation Engine) - zero MediatR/EF Core/repository dependency, callable
/// identically from a Preview, a real Run, and a unit test with no test infrastructure at all.
///
/// DEVIATION FROM THE "SERVICES LIVE IN APPLICATION" CONVENTION - identical to, and for exactly the same
/// reason as, <see cref="Depreciation.DepreciationCalculationService"/>: ERP.Modules.Finance.Domain has no
/// ProjectReference to ERP.Modules.Finance.Application (Application references Domain, never the reverse -
/// the Clean Architecture boundary every Finance sprint respects), and the Domain aggregate itself needs this
/// arithmetic. Since the service has zero repository/EF/MediatR dependency regardless of which project hosts
/// it, it lives here and is called identically from Application. Only the hosting assembly differs; no
/// behaviour, signature, or testability guarantee changes.
/// </summary>
public static class ExchangeDifferenceCalculationService
{
    /// <summary>Functional-currency amounts are stored and posted at 2 decimal places, the same scale every
    /// other Finance posting uses.</summary>
    public const int FunctionalCurrencyDecimals = 2;

    /// <summary>MidpointRounding.AwayFromZero - the identical rounding rule DepreciationCalculationService
    /// applies, so two Finance features never round the same number two different ways.</summary>
    public static decimal Round(decimal amount, int decimals = FunctionalCurrencyDecimals) =>
        Math.Round(amount, decimals, MidpointRounding.AwayFromZero);

    /// <summary>Business Rule 8: a rate must be strictly positive. The Currency module already enforces this
    /// at write time; re-checked here because the value crosses a module boundary over HTTP.</summary>
    public static void EnsureRateIsValid(decimal rate)
    {
        if (rate <= 0m)
        {
            throw new DomainException("EXCHANGE_RATE_INVALID", "An exchange rate must be greater than zero.");
        }
    }

    /// <summary>Foreign-currency amount x rate, rounded to the functional-currency scale. The sign of
    /// <paramref name="foreignAmount"/> is carried through untouched - a credit balance on a debit-natural
    /// Account needs no special case.</summary>
    public static decimal ConvertToFunctional(decimal foreignAmount, decimal rate)
    {
        EnsureRateIsValid(rate);
        return Round(foreignAmount * rate);
    }

    /// <summary>
    /// The single formula behind both difference types (Calculation Engine):
    /// Revalued - Carrying, where Carrying = FC x previousRate and Revalued = FC x revaluationRate.
    /// Unrealized supplies (last carrying rate, closing rate); Realized supplies (booking rate, settlement
    /// rate). Both conversions are rounded before subtracting, so the stored Carrying/Revalued amounts always
    /// reconcile exactly to the stored difference.
    /// </summary>
    public static decimal ExchangeDifference(decimal foreignAmount, decimal previousRate, decimal revaluationRate) =>
        ConvertToFunctional(foreignAmount, revaluationRate) - ConvertToFunctional(foreignAmount, previousRate);

    /// <summary>True when an Account's natural balance sits on the debit side of the accounting equation -
    /// the same normal-balance convention LedgerBalance.ApplyPosting already uses.</summary>
    public static bool IsDebitNatural(AccountGroup accountGroup) =>
        accountGroup is AccountGroup.Asset or AccountGroup.Expense;

    /// <summary>
    /// Sign convention (Calculation Engine, "Sign convention" table): a positive difference on a debit-natural
    /// Account means the asset is worth more in functional terms - a Gain. The identical positive difference on
    /// a credit-natural Account means the obligation is larger in functional terms - a Loss. A zero (or
    /// rounded-to-zero) difference is <see cref="ExchangeDifferenceOutcome.None"/> and never posts a line
    /// (Business Rule 10).
    /// </summary>
    public static ExchangeDifferenceOutcome ClassifyOutcome(AccountGroup accountGroup, decimal difference)
    {
        if (difference == 0m)
        {
            return ExchangeDifferenceOutcome.None;
        }

        var increasesFunctionalValue = difference > 0m;

        return IsDebitNatural(accountGroup)
            ? increasesFunctionalValue ? ExchangeDifferenceOutcome.Gain : ExchangeDifferenceOutcome.Loss
            : increasesFunctionalValue ? ExchangeDifferenceOutcome.Loss : ExchangeDifferenceOutcome.Gain;
    }

    /// <summary>
    /// The always-balanced Debit/Credit pair one result contributes to the Run's consolidated Voucher
    /// (Business Rule 13). Exactly one of <see cref="ExchangeDifferencePostingDirection.AccountDebit"/>/
    /// <see cref="ExchangeDifferencePostingDirection.AccountCredit"/> is positive, mirrored on the contra side,
    /// so Voucher.Create's own "total Debit == total Credit" rule can never fail because of this calculation.
    /// </summary>
    public static ExchangeDifferencePostingDirection BuildPostingDirection(AccountGroup accountGroup, decimal difference)
    {
        var outcome = ClassifyOutcome(accountGroup, difference);
        if (outcome == ExchangeDifferenceOutcome.None)
        {
            return ExchangeDifferencePostingDirection.NoPosting;
        }

        var amount = Math.Abs(Round(difference));

        // A positive difference always grows the Account's own balance on its natural side (a debit-natural
        // Account is debited, a credit-natural Account is credited), regardless of whether that growth reads
        // as a Gain or a Loss - which is precisely why direction and Gain/Loss classification are two separate
        // decisions here rather than one.
        var functionalValueIncreased = difference > 0m;
        var debitsAccount = IsDebitNatural(accountGroup) == functionalValueIncreased;

        return new ExchangeDifferencePostingDirection(
            AccountDebit: debitsAccount ? amount : 0m,
            AccountCredit: debitsAccount ? 0m : amount,
            ContraDebit: debitsAccount ? 0m : amount,
            ContraCredit: debitsAccount ? amount : 0m,
            Outcome: outcome);
    }
}

/// <summary>
/// The pure, four-amount result of <see cref="ExchangeDifferenceCalculationService.BuildPostingDirection"/> -
/// the revalued Account's own side plus the mirrored Exchange Gain/Loss contra side.
/// <see cref="Outcome"/> selects which contra Account the Run posts against.
/// </summary>
public sealed record ExchangeDifferencePostingDirection(
    decimal AccountDebit, decimal AccountCredit, decimal ContraDebit, decimal ContraCredit, ExchangeDifferenceOutcome Outcome)
{
    public static readonly ExchangeDifferencePostingDirection NoPosting = new(0m, 0m, 0m, 0m, ExchangeDifferenceOutcome.None);

    public bool PostsAnything => Outcome != ExchangeDifferenceOutcome.None;
}
