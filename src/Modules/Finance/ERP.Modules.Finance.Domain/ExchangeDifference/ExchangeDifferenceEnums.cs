namespace ERP.Modules.Finance.Domain.ExchangeDifference;

/// <summary>
/// Unrealized: a foreign-currency balance still held at the revaluation date, restated at the closing rate.
/// Realized: a foreign-currency balance actually settled, locked in at the settlement rate
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Business Summary).
/// Immutable after Create (Business Rule 2).
/// </summary>
public enum ExchangeDifferenceType
{
    Unrealized = 0,
    Realized = 1
}

/// <summary>The four mutually exclusive <see cref="RevaluationRun"/> Scope modes (Domain Model).
/// <see cref="ExplicitSettlements"/> is valid only for <see cref="ExchangeDifferenceType.Realized"/>, and the
/// other three only for <see cref="ExchangeDifferenceType.Unrealized"/> (Business Rule 2, Validation
/// Rules).</summary>
public enum RevaluationScopeType
{
    AllForeignCurrencyAccounts = 0,
    Currency = 1,
    ExplicitAccounts = 2,
    ExplicitSettlements = 3
}

/// <summary>Draft (Preview persisted) -> PendingApproval -> Posted / Rejected; Posted -> Reversed
/// (Lifecycle). Mirrors DepreciationRunStatus exactly.</summary>
public enum RevaluationRunStatus
{
    Draft = 0,
    PendingApproval = 1,
    Posted = 2,
    Rejected = 3,
    Reversed = 4
}

/// <summary>Per-result outcome. Eligible -> Posted, or Skipped (a documented, expected non-posting condition)
/// / Failed (a re-validation failure discovered at Post time). Posted is terminal and immutable
/// (Business Rule 12).</summary>
public enum RevaluationResultOutcome
{
    Eligible = 0,
    Posted = 1,
    Skipped = 2,
    Failed = 3
}

/// <summary>Whether this result's own exchange difference is a gain, a loss, or nothing at all - derived from
/// the signed difference AND the Account's own AccountGroup, never from the sign alone
/// (Calculation Engine, "Sign convention").</summary>
public enum ExchangeDifferenceOutcome
{
    None = 0,
    Gain = 1,
    Loss = 2
}

/// <summary>Which already-shipped Finance settlement aggregate a Realized result was recognized from
/// (Business Rule 16). AP/AR invoices carry no currency in this platform, so Cash/Bank transactions are the
/// only settlement source that actually carries foreign-currency information - see the spec's own Known
/// Limitations 3.</summary>
public enum SettlementSourceType
{
    CashTransaction = 0,
    BankTransaction = 1
}
