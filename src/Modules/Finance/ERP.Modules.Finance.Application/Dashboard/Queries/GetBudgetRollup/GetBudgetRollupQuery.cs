using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVsActual;
using ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using BudgetDefinitionStatus = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinitionStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetBudgetRollup;

/// <summary>Financial Dashboard sprint - company-wide Budget vs Actual position for one Fiscal Period: every
/// Approved or Frozen ("active") Budget Definition owning that Period's Fiscal Year, compared against Actual
/// through the existing GetBudgetVsActualQuery (reused unchanged), summed to totals.
///
/// Deviation from spec's own assumption: IBudgetDefinitionRepository exposes no "list by company/period"
/// method (only GetById/GetByWorkflowInstanceId/ExistsWithNameInCompany/Add/Update) - the existing read
/// surface for listing is SearchBudgetDefinitionsQuery (an IBudgetDefinitionSearchReadStore-backed query),
/// dispatched via ISender here, exactly the pattern the task spec itself prescribes for GetBudgetVsActual.
/// A Budget Definition plans against a whole FiscalYear, not a single FiscalPeriod (Business Rule 1), so this
/// query resolves the owning FiscalYear for the requested FiscalPeriodId first.</summary>
public sealed record GetBudgetRollupQuery(Guid FiscalPeriodId) : IQuery<BudgetRollupDto>;

public sealed class GetBudgetRollupQueryHandler(ISender sender, IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBudgetRollupQuery, BudgetRollupDto>
{
    private const int PageSize = 200;

    public async Task<BudgetRollupDto> Handle(GetBudgetRollupQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken);
        if (fiscalYear is null)
        {
            return new BudgetRollupDto(request.FiscalPeriodId, [], 0m, 0m, 0m);
        }

        var lines = new List<BudgetRollupLineDto>();
        var page = 1;
        while (true)
        {
            var pageResult = await sender.Send(
                new SearchBudgetDefinitionsQuery(companyId, new PagedQueryParameters { Page = page, PageSize = PageSize }, fiscalYear.Id, null, null),
                cancellationToken);

            foreach (var definition in pageResult.Items)
            {
                if (definition.Status is not (nameof(BudgetDefinitionStatus.Approved) or nameof(BudgetDefinitionStatus.Frozen)))
                {
                    continue;
                }

                var comparison = await sender.Send(
                    new GetBudgetVsActualQuery(definition.Id, null, request.FiscalPeriodId, null, null), cancellationToken);

                lines.Add(new BudgetRollupLineDto(
                    definition.Id, definition.Name, comparison.TotalBudgetAmount, comparison.TotalActualAmount,
                    comparison.TotalActualAmount - comparison.TotalBudgetAmount));
            }

            if (page * PageSize >= pageResult.TotalCount)
            {
                break;
            }

            page++;
        }

        var totalBudget = lines.Sum(l => l.BudgetAmount);
        var totalActual = lines.Sum(l => l.ActualAmount);

        return new BudgetRollupDto(request.FiscalPeriodId, lines, totalBudget, totalActual, totalActual - totalBudget);
    }
}
