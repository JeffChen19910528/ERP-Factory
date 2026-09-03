using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using RevaluationResultAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResult;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Mapping;

/// <summary>Hand-written projection, mirroring DepreciationMapping exactly (this codebase uses no
/// object-mapping library in Finance).</summary>
public static class ExchangeDifferenceMapping
{
    public static RevaluationResultDto ToDto(this RevaluationResultAggregate result) => new(
        result.Id,
        result.AccountId,
        result.CurrencyId,
        result.FiscalPeriodId,
        result.AccountGroup.ToString(),
        result.ForeignCurrencyAmount,
        result.PreviousRate,
        result.RevaluationRate,
        result.CarryingFunctionalAmount,
        result.RevaluedFunctionalAmount,
        result.ExchangeDifferenceAmount,
        result.DifferenceOutcome.ToString(),
        result.Outcome.ToString(),
        result.SkipReason,
        result.FailureReason,
        result.SettlementSourceType?.ToString(),
        result.SettlementReferenceId,
        result.VoucherId);

    public static RevaluationRunDto ToDto(this RevaluationRunAggregate run) => new(
        run.Id,
        run.RunNumber,
        run.DifferenceType.ToString(),
        run.FiscalPeriodId,
        run.RevaluationDate,
        run.ScopeType.ToString(),
        run.ScopeCurrencyId,
        run.ScopeAccountIds,
        run.ExchangeGainAccountId,
        run.ExchangeLossAccountId,
        run.Status.ToString(),
        run.WorkflowInstanceId,
        run.VoucherId,
        run.ReversalVoucherId,
        run.ReversalReason,
        run.RejectionReason,
        run.TotalExchangeGain,
        run.TotalExchangeLoss,
        run.Results.Select(r => r.ToDto()).ToList());
}
