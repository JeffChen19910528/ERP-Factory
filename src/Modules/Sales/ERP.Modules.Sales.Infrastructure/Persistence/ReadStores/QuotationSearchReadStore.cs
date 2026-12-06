using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Quotations.Dtos;
using ERP.Modules.Sales.Application.Quotations.Queries.SearchQuotations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class QuotationSearchReadStore(SalesDbContext dbContext) : IQuotationSearchReadStore
{
    public async Task<PagedResult<QuotationDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Quotations.AsNoTracking().Where(q => q.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(q => q.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(q => q.Code) : query.OrderBy(q => q.Code),
            "quotationDate" => parameters.Descending ? query.OrderByDescending(q => q.QuotationDate) : query.OrderBy(q => q.QuotationDate),
            _ => query.OrderByDescending(q => q.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var quotations = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = quotations.Select(q => new QuotationDto(
            q.Id, q.Code, q.CustomerId, q.WarehouseId, q.CurrencyId, q.ExchangeRate, q.QuotationDate, q.ExpiryDate,
            q.SalespersonId, q.DepartmentId, q.Remark, q.Status.ToString(), q.ConvertedSalesOrderId, q.WorkflowInstanceId, q.TotalAmount,
            q.Lines.Select(l => new QuotationLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId, l.Remark, l.LineTotal)).ToArray()
        )).ToList();

        return new PagedResult<QuotationDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
