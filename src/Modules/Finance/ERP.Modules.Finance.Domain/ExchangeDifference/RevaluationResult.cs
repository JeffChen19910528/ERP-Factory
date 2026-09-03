using ERP.Modules.Finance.Domain.Accounts;
using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.ExchangeDifference;

/// <summary>
/// Owned child of <see cref="RevaluationRun"/> - one immutable row per Account (Unrealized) or per settlement
/// (Realized) the Run's Scope touched, including the ones it deliberately Skipped, so the history is a complete
/// record of what was considered and not only of what posted (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Domain Model).
///
/// Business Rule 12 - once <see cref="Outcome"/> is <see cref="RevaluationResultOutcome.Posted"/>, no method
/// here mutates any field other than <see cref="ClearPostedIdempotencyKey"/>, which only an explicit Reversal
/// ever calls. There is no update command, no update endpoint, and no repository path that edits a posted row.
/// </summary>
public sealed class RevaluationResult : Entity<Guid>
{
    public Guid RevaluationRunId { get; private set; }

    /// <summary>Denormalized from the owning Run so <see cref="PostedIdempotencyKey"/>'s unique index can be
    /// Company-scoped without reaching through the owner, and so the tenancy of every posted FX row is
    /// directly assertable (Idempotency).</summary>
    public Guid CompanyId { get; private set; }

    /// <summary>The revalued General Ledger Account. For a Realized result this is the settlement Cash/Bank
    /// Account's own LinkedGlAccountId.</summary>
    public Guid AccountId { get; private set; }

    public Guid CurrencyId { get; private set; }

    /// <summary>Denormalized from the owning Run's header - the idempotency scope for an Unrealized
    /// result.</summary>
    public Guid FiscalPeriodId { get; private set; }

    /// <summary>Snapshotted from the Account at Preview time - drives the Gain/Loss classification and the
    /// Debit/Credit direction (Calculation Engine, "Sign convention").</summary>
    public AccountGroup AccountGroup { get; private set; }

    /// <summary>The signed foreign-currency balance (Unrealized) or settled amount (Realized).</summary>
    public decimal ForeignCurrencyAmount { get; private set; }

    /// <summary>The rate this balance was previously carried at - the last Posted, not-Reversed revaluation's
    /// own rate, else the Fiscal Period's opening rate. Stored so every posting stays permanently
    /// self-explanatory and reproducible without re-querying the Currency module.</summary>
    public decimal PreviousRate { get; private set; }

    public decimal RevaluationRate { get; private set; }

    public decimal CarryingFunctionalAmount { get; private set; }

    public decimal RevaluedFunctionalAmount { get; private set; }

    /// <summary>Revalued - Carrying, signed. Positive means the functional value grew, which is a Gain on a
    /// debit-natural Account and a Loss on a credit-natural one.</summary>
    public decimal ExchangeDifferenceAmount { get; private set; }

    public ExchangeDifferenceOutcome DifferenceOutcome { get; private set; }

    public RevaluationResultOutcome Outcome { get; private set; }

    public string? SkipReason { get; private set; }

    public string? FailureReason { get; private set; }

    public SettlementSourceType? SettlementSourceType { get; private set; }

    public Guid? SettlementReferenceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    /// <summary>
    /// NULL unless this result is Posted. Backed by the filtered unique index
    /// UX_RevaluationResult_Company_PostedIdempotencyKey (Idempotency) - the real database-level guarantee that
    /// the same Account/Period (or the same settlement) is never revalued twice, rather than an application-only
    /// check. Cleared by an explicit Reversal so the period legitimately becomes revaluable again.
    /// </summary>
    public string? PostedIdempotencyKey { get; private set; }

    private RevaluationResult()
    {
    }

    internal RevaluationResult(Guid revaluationRunId, Guid companyId, RevaluationResultInput input)
        : base(Guid.NewGuid())
    {
        RevaluationRunId = revaluationRunId;
        CompanyId = companyId;
        AccountId = input.AccountId;
        CurrencyId = input.CurrencyId;
        FiscalPeriodId = input.FiscalPeriodId;
        AccountGroup = input.AccountGroup;
        ForeignCurrencyAmount = input.ForeignCurrencyAmount;
        PreviousRate = input.PreviousRate;
        RevaluationRate = input.RevaluationRate;
        CarryingFunctionalAmount = input.CarryingFunctionalAmount;
        RevaluedFunctionalAmount = input.RevaluedFunctionalAmount;
        ExchangeDifferenceAmount = input.ExchangeDifferenceAmount;
        DifferenceOutcome = input.DifferenceOutcome;
        Outcome = input.Outcome;
        SkipReason = input.SkipReason;
        FailureReason = input.FailureReason;
        SettlementSourceType = input.SettlementSourceType;
        SettlementReferenceId = input.SettlementReferenceId;
    }

    /// <summary>The idempotency key this result WOULD claim if it posted - computed identically at Preview
    /// time (to Skip an already-revalued candidate) and at Post time (to claim it). "U|Account|Period" for an
    /// Unrealized result, "R|Source|Reference" for a Realized one (Idempotency).</summary>
    public static string BuildIdempotencyKey(Guid accountId, Guid fiscalPeriodId) => $"U|{accountId}|{fiscalPeriodId}";

    public static string BuildIdempotencyKey(SettlementSourceType settlementSourceType, Guid settlementReferenceId) =>
        $"R|{settlementSourceType}|{settlementReferenceId}";

    public string ExpectedIdempotencyKey =>
        SettlementReferenceId is not null && SettlementSourceType is not null
            ? BuildIdempotencyKey(SettlementSourceType.Value, SettlementReferenceId.Value)
            : BuildIdempotencyKey(AccountId, FiscalPeriodId);

    /// <summary>Called only by the owning <see cref="RevaluationRun.MarkResultPosted"/>. Every Posted result of
    /// one Run shares exactly one Voucher (Business Rule 13).</summary>
    internal void MarkPosted(Guid voucherId)
    {
        Outcome = RevaluationResultOutcome.Posted;
        VoucherId = voucherId;
        PostedIdempotencyKey = ExpectedIdempotencyKey;
    }

    /// <summary>e.g. the Account was deactivated, or its own Fiscal Period closed, between Create and Post -
    /// per-result failure isolation, the Run's remaining Eligible results still post normally
    /// (Edge Cases).</summary>
    internal void MarkFailed(string reason) => (Outcome, FailureReason) = (RevaluationResultOutcome.Failed, reason);

    /// <summary>Called only by <see cref="RevaluationRun.Reverse"/>. Releases this result's claim on its
    /// (Account, Period) / settlement so the balance can legitimately be revalued again, while leaving
    /// Outcome == Posted and every computed amount untouched - the history row is preserved verbatim
    /// (Lifecycle - Reverse).</summary>
    internal void ClearPostedIdempotencyKey() => PostedIdempotencyKey = null;
}

/// <summary>The already-computed snapshot <see cref="RevaluationRun.Create"/> persists - this record performs
/// no calculation of its own, it only carries what the Application-layer Preview already determined.</summary>
public sealed record RevaluationResultInput(
    Guid AccountId,
    Guid CurrencyId,
    Guid FiscalPeriodId,
    AccountGroup AccountGroup,
    decimal ForeignCurrencyAmount,
    decimal PreviousRate,
    decimal RevaluationRate,
    decimal CarryingFunctionalAmount,
    decimal RevaluedFunctionalAmount,
    decimal ExchangeDifferenceAmount,
    ExchangeDifferenceOutcome DifferenceOutcome,
    RevaluationResultOutcome Outcome,
    string? SkipReason,
    string? FailureReason,
    SettlementSourceType? SettlementSourceType,
    Guid? SettlementReferenceId);
