using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using MediatR;
using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;

namespace ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVsActual;

/// <summary>
/// Groups one Budget Version's own Lines by Account and joins each group's summed Amount against the
/// LedgerBalance projection for the same Account/Fiscal Period/Company - never a second aggregation of raw
/// Journal Entries (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 8). Omitting
/// BudgetVersionId compares the Definition's current Version. A Department or Category filter narrows the
/// Budget side only, since LedgerBalance carries no such dimension today (Constraints).
/// </summary>
public sealed record GetBudgetVsActualQuery(
    Guid BudgetDefinitionId, Guid? BudgetVersionId, Guid? FiscalPeriodId, Guid? DepartmentId, BudgetCategory? Category)
    : IQuery<BudgetVsActualDto>;

public sealed class GetBudgetVsActualQueryHandler(BudgetActualResolver resolver, ICurrentUserContext currentUser)
    : IRequestHandler<GetBudgetVsActualQuery, BudgetVsActualDto>
{
    public async Task<BudgetVsActualDto> Handle(GetBudgetVsActualQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var comparison = await resolver.ResolveAsync(
            companyId, request.BudgetDefinitionId,
            new BudgetComparisonFilter(request.BudgetVersionId, request.FiscalPeriodId, request.DepartmentId, request.Category),
            cancellationToken);

        return new BudgetVsActualDto(
            comparison.Definition.Id, comparison.Version.Id, comparison.Version.VersionNumber, comparison.Rows,
            comparison.TotalBudgetAmount, comparison.TotalActualAmount);
    }
}
