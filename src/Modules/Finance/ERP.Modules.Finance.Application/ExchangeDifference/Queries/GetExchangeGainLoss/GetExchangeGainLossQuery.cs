using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ExchangeDifferenceOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceOutcome;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;
using RevaluationRunStatus = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRunStatus;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetExchangeGainLoss;

/// <summary>Realized/unrealized exchange gain and loss totals for one Fiscal Period, computed from Posted,
/// not-Reversed RevaluationResult rows only (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Reporting Requirements #3).</summary>
public sealed record GetExchangeGainLossQuery(Guid FiscalPeriodId) : IQuery<ExchangeGainLossDto>;

public sealed class GetExchangeGainLossQueryHandler(IRevaluationRunRepository runRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetExchangeGainLossQuery, ExchangeGainLossDto>
{
    public async Task<ExchangeGainLossDto> Handle(GetExchangeGainLossQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var runs = await runRepository.GetPostedByFiscalPeriodAsync(companyId, request.FiscalPeriodId, cancellationToken);

        // "Posted, not-Reversed" (Reporting Requirements #3): a Run that has since been Reversed no longer
        // contributes to the reported totals, even though its Result rows still carry Outcome == Posted
        // (Business Rule 12 - the history row itself is never mutated by a Reversal).
        var postedResults = runs
            .Where(r => r.Status == RevaluationRunStatus.Posted)
            .SelectMany(r => r.Results.Select(res => (Run: r, Result: res)))
            .Where(x => x.Result.Outcome == RevaluationResultOutcome.Posted)
            .ToList();

        decimal RealizedGain() => Sum(postedResults, ExchangeDifferenceType.Realized, ExchangeDifferenceOutcome.Gain);
        decimal RealizedLoss() => Sum(postedResults, ExchangeDifferenceType.Realized, ExchangeDifferenceOutcome.Loss);
        decimal UnrealizedGain() => Sum(postedResults, ExchangeDifferenceType.Unrealized, ExchangeDifferenceOutcome.Gain);
        decimal UnrealizedLoss() => Sum(postedResults, ExchangeDifferenceType.Unrealized, ExchangeDifferenceOutcome.Loss);

        var byCurrency = postedResults
            .GroupBy(x => x.Result.CurrencyId)
            .Select(g => new ExchangeGainLossByCurrencyDto(
                g.Key,
                Sum(g.ToList(), ExchangeDifferenceType.Realized, ExchangeDifferenceOutcome.Gain),
                Sum(g.ToList(), ExchangeDifferenceType.Realized, ExchangeDifferenceOutcome.Loss),
                Sum(g.ToList(), ExchangeDifferenceType.Unrealized, ExchangeDifferenceOutcome.Gain),
                Sum(g.ToList(), ExchangeDifferenceType.Unrealized, ExchangeDifferenceOutcome.Loss)))
            .OrderBy(d => d.CurrencyId)
            .ToList();

        return new ExchangeGainLossDto(request.FiscalPeriodId, RealizedGain(), RealizedLoss(), UnrealizedGain(), UnrealizedLoss(), byCurrency);
    }

    private static decimal Sum(
        IReadOnlyList<(global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun Run, global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResult Result)> results,
        ExchangeDifferenceType differenceType, ExchangeDifferenceOutcome outcome) =>
        results
            .Where(x => x.Run.DifferenceType == differenceType && x.Result.DifferenceOutcome == outcome)
            .Sum(x => Math.Abs(x.Result.ExchangeDifferenceAmount));
}
