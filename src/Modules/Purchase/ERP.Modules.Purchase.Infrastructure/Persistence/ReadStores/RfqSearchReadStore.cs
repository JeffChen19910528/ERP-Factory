using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.Rfqs.Dtos;
using ERP.Modules.Purchase.Application.Rfqs.Queries.SearchRfqs;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class RfqSearchReadStore(PurchaseDbContext dbContext) : IRfqSearchReadStore
{
    public async Task<PagedResult<RfqDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Rfqs.AsNoTracking()
            .Include(r => r.Lines)
            .Include(r => r.SourceRequests)
            .Include(r => r.Suppliers)
            .Where(r => r.CompanyId == companyId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "expirationDate" => parameters.Descending ? query.OrderByDescending(r => r.ExpirationDate) : query.OrderBy(r => r.ExpirationDate),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var rfqs = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = rfqs.Select(r => new RfqDto(
            r.Id, r.Code, r.PreviousRfqId, r.ExpirationDate, r.Remark,
            RfqEffectiveStatusCalculator.Compute(r.Status, r.ExpirationDate, today).ToString(),
            r.SourceRequests.Select(s => s.PurchaseRequestId).ToArray(),
            r.Lines.Select(l => new RfqLineDto(l.Id, l.ProductId, l.Description, l.Quantity, l.WarehouseId)).ToArray(),
            r.Suppliers.Select(s => new RfqSupplierDto(s.Id, s.SupplierId, s.InvitedAt)).ToArray()
        )).ToList();

        return new PagedResult<RfqDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
