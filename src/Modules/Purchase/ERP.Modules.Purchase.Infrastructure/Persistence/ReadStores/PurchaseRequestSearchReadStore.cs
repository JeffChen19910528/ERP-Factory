using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.Modules.Purchase.Application.PurchaseRequests.Queries.SearchPurchaseRequests;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class PurchaseRequestSearchReadStore(PurchaseDbContext dbContext) : IPurchaseRequestSearchReadStore
{
    public async Task<PagedResult<PurchaseRequestDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.PurchaseRequests.AsNoTracking().Where(r => r.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "requiredDate" => parameters.Descending ? query.OrderByDescending(r => r.RequiredDate) : query.OrderBy(r => r.RequiredDate),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var requests = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = requests.Select(r => new PurchaseRequestDto(
            r.Id, r.Code, r.DepartmentId, r.RequestedBy, r.RequestedByName, r.Priority.ToString(), r.RequiredDate,
            r.CostCenter, r.BudgetReference, r.Remark, r.Status.ToString(), r.WorkflowInstanceId,
            r.Lines.Select(l => new PurchaseRequestLineDto(l.Id, l.ProductId, l.Description, l.Quantity, l.WarehouseId, l.Remark)).ToArray()
        )).ToList();

        return new PagedResult<PurchaseRequestDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
