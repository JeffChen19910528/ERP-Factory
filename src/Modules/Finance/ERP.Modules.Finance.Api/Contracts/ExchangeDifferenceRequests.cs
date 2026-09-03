using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using RevaluationScopeType = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationScopeType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record RevaluationSettlementItemRequest(string SettlementSourceType, Guid SettlementReferenceId, DateOnly BookingRateDate);

public sealed record PreviewRevaluationRunRequest(
    ExchangeDifferenceType DifferenceType, Guid FiscalPeriodId, DateOnly RevaluationDate, RevaluationScopeType ScopeType,
    Guid? ScopeCurrencyId, IReadOnlyList<Guid>? ScopeAccountIds, IReadOnlyList<RevaluationSettlementItemRequest>? Settlements);

public sealed record CreateRevaluationRunRequest(
    ExchangeDifferenceType DifferenceType, Guid FiscalPeriodId, DateOnly RevaluationDate, RevaluationScopeType ScopeType,
    Guid? ScopeCurrencyId, IReadOnlyList<Guid>? ScopeAccountIds, IReadOnlyList<RevaluationSettlementItemRequest>? Settlements,
    Guid ExchangeGainAccountId, Guid ExchangeLossAccountId);

public sealed record ReverseRevaluationRunRequest(string ReversalReason, DateOnly ReversalPostingDate);
