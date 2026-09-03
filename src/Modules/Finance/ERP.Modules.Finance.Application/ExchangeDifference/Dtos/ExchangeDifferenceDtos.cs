using ExchangeDifferenceOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceOutcome;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Dtos;

/// <summary>One persisted RevaluationResult row (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Domain Model). Every rate and every converted amount is returned, so the
/// posting stays self-explanatory in the UI without a second rate lookup.</summary>
public sealed record RevaluationResultDto(
    Guid Id,
    Guid AccountId,
    Guid CurrencyId,
    Guid FiscalPeriodId,
    string AccountGroup,
    decimal ForeignCurrencyAmount,
    decimal PreviousRate,
    decimal RevaluationRate,
    decimal CarryingFunctionalAmount,
    decimal RevaluedFunctionalAmount,
    decimal ExchangeDifferenceAmount,
    string DifferenceOutcome,
    string Outcome,
    string? SkipReason,
    string? FailureReason,
    string? SettlementSourceType,
    Guid? SettlementReferenceId,
    Guid? VoucherId);

public sealed record RevaluationRunDto(
    Guid Id,
    string RunNumber,
    string DifferenceType,
    Guid FiscalPeriodId,
    DateOnly RevaluationDate,
    string ScopeType,
    Guid? ScopeCurrencyId,
    IReadOnlyList<Guid> ScopeAccountIds,
    Guid ExchangeGainAccountId,
    Guid ExchangeLossAccountId,
    string Status,
    Guid? WorkflowInstanceId,
    Guid? VoucherId,
    Guid? ReversalVoucherId,
    string? ReversalReason,
    string? RejectionReason,
    decimal TotalExchangeGain,
    decimal TotalExchangeLoss,
    IReadOnlyList<RevaluationResultDto> Results);

/// <summary>A single Preview line - computed but never persisted, so it deliberately carries no Id (mirrors
/// DepreciationRunPreviewLineDto's own separation from DepreciationRunLineDto).</summary>
public sealed record RevaluationPreviewLineDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string AccountGroup,
    Guid CurrencyId,
    Guid FiscalPeriodId,
    decimal ForeignCurrencyAmount,
    decimal PreviousRate,
    decimal RevaluationRate,
    decimal CarryingFunctionalAmount,
    decimal RevaluedFunctionalAmount,
    decimal ExchangeDifferenceAmount,
    string DifferenceOutcome,
    string Outcome,
    string? SkipReason,
    string? FailureReason,
    string? SettlementSourceType,
    Guid? SettlementReferenceId);

public sealed record RevaluationPreviewDto(
    string DifferenceType,
    Guid FiscalPeriodId,
    DateOnly RevaluationDate,
    string ScopeType,
    Guid? ScopeCurrencyId,
    IReadOnlyList<Guid> ScopeAccountIds,
    IReadOnlyList<RevaluationPreviewLineDto> Lines)
{
    public int EligibleCount => Lines.Count(l => l.Outcome == nameof(RevaluationResultOutcome.Eligible));

    public int SkippedCount => Lines.Count(l => l.Outcome == nameof(RevaluationResultOutcome.Skipped));

    public decimal TotalExchangeGain => Lines
        .Where(l => l.DifferenceOutcome == nameof(ExchangeDifferenceOutcome.Gain))
        .Sum(l => Math.Abs(l.ExchangeDifferenceAmount));

    public decimal TotalExchangeLoss => Lines
        .Where(l => l.DifferenceOutcome == nameof(ExchangeDifferenceOutcome.Loss))
        .Sum(l => Math.Abs(l.ExchangeDifferenceAmount));
}

/// <summary>One foreign-currency-denominated Account's current exposure at a requested rate date - the
/// read-only "Foreign Currency Balance / Currency Exposure" model (Reporting Requirements). Built from the
/// same preview computation the Revaluation Preview uses, so the two views can never disagree.</summary>
public sealed record ForeignCurrencyBalanceDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string AccountGroup,
    Guid CurrencyId,
    Guid FiscalPeriodId,
    decimal ForeignCurrencyAmount,
    decimal PreviousRate,
    decimal RateAsOfDate,
    decimal CarryingFunctionalAmount,
    decimal RevaluedFunctionalAmount,
    decimal UnrealizedExchangeDifference,
    string DifferenceOutcome,
    bool AlreadyRevaluedForPeriod,
    string? UnavailableReason);

/// <summary>Grouped exposure per currency across every foreign-currency Account in scope.</summary>
public sealed record CurrencyExposureDto(
    Guid CurrencyId,
    int AccountCount,
    decimal TotalForeignCurrencyAmount,
    decimal TotalCarryingFunctionalAmount,
    decimal TotalRevaluedFunctionalAmount,
    decimal TotalUnrealizedExchangeDifference);

public sealed record ForeignCurrencyBalanceReportDto(
    Guid FiscalPeriodId,
    DateOnly AsOfDate,
    IReadOnlyList<ForeignCurrencyBalanceDto> Balances,
    IReadOnlyList<CurrencyExposureDto> ExposureByCurrency);

/// <summary>Realized/unrealized exchange gain and loss totals for one Fiscal Period, computed from Posted,
/// not-Reversed RevaluationResult rows only (Reporting Requirements).</summary>
public sealed record ExchangeGainLossByCurrencyDto(
    Guid CurrencyId,
    decimal RealizedGain,
    decimal RealizedLoss,
    decimal UnrealizedGain,
    decimal UnrealizedLoss)
{
    public decimal NetExchangeDifference => RealizedGain - RealizedLoss + UnrealizedGain - UnrealizedLoss;
}

public sealed record ExchangeGainLossDto(
    Guid FiscalPeriodId,
    decimal RealizedGain,
    decimal RealizedLoss,
    decimal UnrealizedGain,
    decimal UnrealizedLoss,
    IReadOnlyList<ExchangeGainLossByCurrencyDto> ByCurrency)
{
    public decimal NetExchangeDifference => RealizedGain - RealizedLoss + UnrealizedGain - UnrealizedLoss;
}

/// <summary>Per-Account revaluation status inside one Fiscal Period - which foreign-currency Accounts have
/// already been revalued and which are still outstanding.</summary>
public sealed record RevaluationStatusLineDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    Guid CurrencyId,
    bool IsRevalued,
    Guid? RevaluationRunId,
    string? RunNumber,
    decimal? ExchangeDifferenceAmount,
    Guid? VoucherId);

public sealed record RevaluationStatusDto(
    Guid FiscalPeriodId,
    int TotalForeignCurrencyAccounts,
    int RevaluedAccounts,
    int OutstandingAccounts,
    IReadOnlyList<RevaluationStatusLineDto> Lines);

/// <summary>One settlement a Realized Run should recognize exchange difference for (Lifecycle - "Preview a
/// Run", ExplicitSettlements). The caller supplies the booking-rate date because this platform's AP/AR
/// invoices carry no currency and no booking rate - see the spec's own Known Limitations 3.</summary>
public sealed record RevaluationSettlementRequest(string SettlementSourceType, Guid SettlementReferenceId, DateOnly BookingRateDate);
