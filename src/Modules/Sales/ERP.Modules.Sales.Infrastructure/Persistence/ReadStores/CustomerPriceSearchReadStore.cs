using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CustomerPrices.Dtos;
using ERP.Modules.Sales.Application.CustomerPrices.Queries.SearchCustomerPrices;
using Microsoft.EntityFrameworkCore;
using CustomerPriceStatus = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPriceStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class CustomerPriceSearchReadStore(SalesDbContext dbContext) : ICustomerPriceSearchReadStore
{
    public async Task<PagedResult<CustomerPriceDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, Guid? customerId, Guid? productId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CustomerPrices.AsNoTracking().Where(c => c.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CustomerPriceStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(c => c.Status == parsedStatus);
        }

        if (customerId.HasValue)
        {
            query = query.Where(c => c.CustomerId == customerId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(c => c.ProductId == productId.Value);
        }

        query = parameters.Sort switch
        {
            "priority" => parameters.Descending ? query.OrderByDescending(c => c.Priority) : query.OrderBy(c => c.Priority),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var customerPrices = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = customerPrices.Select(c => new CustomerPriceDto(
            c.Id, c.CustomerId, c.ProductId, c.CurrencyId, c.PricingType.ToString(), c.UnitPrice, c.DiscountPercentage?.Value,
            c.MinQuantity, c.EffectiveFrom, c.EffectiveTo, c.Priority, c.Status.ToString(), c.RuleDefinitionId, c.CreatedAt
        )).ToList();

        return new PagedResult<CustomerPriceDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
