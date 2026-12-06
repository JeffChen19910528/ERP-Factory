using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionCalculations.Dtos;
using ERP.Modules.Sales.Application.CommissionCalculations.Queries.SearchCommissionCalculations;
using Microsoft.EntityFrameworkCore;
using CommissionCalculationStatus = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculationStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class CommissionCalculationSearchReadStore(SalesDbContext dbContext) : ICommissionCalculationSearchReadStore
{
    public async Task<PagedResult<CommissionCalculationDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, Guid? salespersonId, Guid? salesOrderId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CommissionCalculations.AsNoTracking().Where(c => c.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CommissionCalculationStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(c => c.Status == parsedStatus);
        }

        if (salespersonId is { } spid)
        {
            query = query.Where(c => c.SalespersonId == spid);
        }

        if (salesOrderId is { } soid)
        {
            query = query.Where(c => c.SalesOrderId == soid);
        }

        query = query.OrderByDescending(c => c.CreatedAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var calculations = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = calculations.Select(c => new CommissionCalculationDto(
            c.Id, c.SalesOrderId, c.SalespersonId, c.CommissionPlanId, c.OrderTotal, c.ComputedAmount, c.Status.ToString(),
            c.RejectionReason, c.VoidReason, c.CreatedAt
        )).ToList();

        return new PagedResult<CommissionCalculationDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
