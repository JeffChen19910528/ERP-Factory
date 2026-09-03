namespace ERP.Modules.Finance.Domain.TaxPosting;

/// <summary>
/// A pure, stateless, deterministic calculation function set - zero MediatR/EF Core/repository dependency,
/// callable identically from a Preview, a real Posting, and a unit test with no test infrastructure at all.
///
/// DEVIATION FROM THE "SERVICES LIVE IN APPLICATION" CONVENTION - identical to, and for exactly the same
/// reason as, ExchangeDifferenceCalculationService/DepreciationCalculationService: ERP.Modules.Finance.Domain
/// has no ProjectReference to ERP.Modules.Finance.Application, and the Domain aggregate itself needs this
/// arithmetic. Only the hosting assembly differs; no behaviour, signature, or testability guarantee changes.
///
/// Rate convention: a Tax Rate is a percentage (e.g. 10 means 10%), matching the convention Sales
/// (SalesOrderLine.ApplyTax, a 10% rate on a 720 LineTotal producing a 72 TaxAmount) already established for
/// consuming the Tax module's GetRateAsOf API.
/// </summary>
public static class TaxPostingCalculationService
{
    /// <summary>Tax amounts are stored and posted at 2 decimal places, the same scale every other Finance
    /// posting uses.</summary>
    public const int TaxAmountDecimals = 2;

    public static decimal Round(decimal amount, int decimals = TaxAmountDecimals) =>
        Math.Round(amount, decimals, MidpointRounding.AwayFromZero);

    /// <summary>TaxableAmount x Rate% , rounded to the posting scale.</summary>
    public static decimal ComputeTaxAmount(decimal taxableAmount, decimal rate) => Round(taxableAmount * rate / 100m);

    /// <summary>
    /// Business Rule (Tax Exemption): no Tax Profile, a non-positive Taxable Amount, or a resolved zero rate
    /// all mean the source transaction carries no tax to post - the caller must Skip, never fabricate a
    /// zero-amount posting line (mirrors ExchangeDifferenceCalculationService.ClassifyOutcome's own
    /// "a rounded-to-zero difference never posts a line" rule).
    /// </summary>
    public static bool IsExempt(Guid? taxProfileId, decimal taxableAmount, decimal rate) =>
        taxProfileId is null || taxableAmount <= 0m || rate <= 0m;

    /// <summary>
    /// The always-balanced Debit/Credit pair one Tax Posting contributes to its Voucher. Input Tax debits the
    /// tax-receivable Account (an asset - tax the company can reclaim) against a credit to the source document's
    /// own payable/expense side; Output Tax credits the tax-payable Account (a liability - tax the company owes)
    /// against a debit to the source document's own receivable/revenue side. Exactly one of TaxAccountDebit/
    /// TaxAccountCredit is positive, mirrored on the contra side, so Voucher.Create's own "total Debit == total
    /// Credit" rule can never fail because of this calculation.
    /// </summary>
    public static TaxPostingDirection BuildPostingDirection(TaxDirection direction, decimal taxAmount)
    {
        if (taxAmount <= 0m)
        {
            return TaxPostingDirection.NoPosting;
        }

        var amount = Round(taxAmount);

        return direction == TaxDirection.Input
            ? new TaxPostingDirection(TaxAccountDebit: amount, TaxAccountCredit: 0m, ContraDebit: 0m, ContraCredit: amount)
            : new TaxPostingDirection(TaxAccountDebit: 0m, TaxAccountCredit: amount, ContraDebit: amount, ContraCredit: 0m);
    }
}

/// <summary>The pure, four-amount result of <see cref="TaxPostingCalculationService.BuildPostingDirection"/> -
/// the Tax Account's own side plus the mirrored contra side against the source document's own account.</summary>
public sealed record TaxPostingDirection(decimal TaxAccountDebit, decimal TaxAccountCredit, decimal ContraDebit, decimal ContraCredit)
{
    public static readonly TaxPostingDirection NoPosting = new(0m, 0m, 0m, 0m);

    public bool PostsAnything => TaxAccountDebit > 0m || TaxAccountCredit > 0m;
}
