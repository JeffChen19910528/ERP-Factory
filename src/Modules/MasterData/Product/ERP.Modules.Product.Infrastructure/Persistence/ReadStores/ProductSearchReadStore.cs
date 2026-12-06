using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Product.Application.Products.Dtos;
using ERP.Modules.Product.Application.Products.Queries.SearchProducts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Product.Infrastructure.Persistence.ReadStores;

public sealed class ProductSearchReadStore(ProductDbContext dbContext) : IProductSearchReadStore
{
    public async Task<PagedResult<ProductDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Products.AsNoTracking().Where(p => p.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(p => p.Code.Contains(keyword) || p.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var products = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = products.Select(p => new ProductDto(
            p.Id, p.Code, p.Name, p.Description, p.Type.ToString(), p.Status.ToString(), p.CategoryId, p.UnitOfMeasureId,
            p.StandardCost, p.IsSaleable, p.IsPurchasable, p.TrackInventory,
            p.AlternateCodes.Select(a => new ProductAlternateCodeDto(a.Id, a.Type.ToString(), a.Value)).ToArray()
        )).ToList();

        return new PagedResult<ProductDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
