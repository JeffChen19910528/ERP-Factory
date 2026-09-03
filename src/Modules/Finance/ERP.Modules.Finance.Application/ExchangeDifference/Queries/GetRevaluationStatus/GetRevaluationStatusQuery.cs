using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.SharedKernel.Context;
using MediatR;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;
using RevaluationRunStatus = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRunStatus;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetRevaluationStatus;

/// <summary>Per-Account revaluation status inside one Fiscal Period: which foreign-currency Accounts have
/// already been revalued (Posted, not-Reversed) and which are still outstanding (docs/specifications/usecases/
/// finance/ExchangeDifferenceManagement.md, API table).</summary>
public sealed record GetRevaluationStatusQuery(Guid FiscalPeriodId) : IQuery<RevaluationStatusDto>;

public sealed class GetRevaluationStatusQueryHandler(
    RevaluationPreviewService previewService, IRevaluationRunRepository runRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetRevaluationStatusQuery, RevaluationStatusDto>
{
    public async Task<RevaluationStatusDto> Handle(GetRevaluationStatusQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var accounts = await previewService.GetForeignCurrencyAccountsAsync(companyId, null, null, cancellationToken);

        var runs = await runRepository.GetPostedByFiscalPeriodAsync(companyId, request.FiscalPeriodId, cancellationToken);
        var postedByAccount = runs
            .Where(r => r.Status == RevaluationRunStatus.Posted)
            .SelectMany(r => r.Results.Select(res => (Run: r, Result: res)))
            .Where(x => x.Result.Outcome == RevaluationResultOutcome.Posted)
            .GroupBy(x => x.Result.AccountId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Run.CreatedAt).First());

        var lines = accounts
            .Select(account =>
            {
                var revalued = postedByAccount.TryGetValue(account.Id, out var match);
                return new RevaluationStatusLineDto(
                    account.Id, account.AccountCode, account.AccountName, account.CurrencyId!.Value, revalued,
                    revalued ? match.Run.Id : null, revalued ? match.Run.RunNumber : null,
                    revalued ? match.Result.ExchangeDifferenceAmount : null, revalued ? match.Result.VoucherId : null);
            })
            .OrderBy(l => l.AccountCode, StringComparer.Ordinal)
            .ToList();

        var revaluedCount = lines.Count(l => l.IsRevalued);

        return new RevaluationStatusDto(request.FiscalPeriodId, lines.Count, revaluedCount, lines.Count - revaluedCount, lines);
    }
}
