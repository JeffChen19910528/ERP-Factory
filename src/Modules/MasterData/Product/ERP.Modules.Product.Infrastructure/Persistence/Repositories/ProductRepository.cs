using Microsoft.EntityFrameworkCore;
using ProductEntity = global::ERP.Modules.Product.Domain.Products.Product;
using IProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Product.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(ProductDbContext dbContext) : EfRepository<ProductEntity, Guid>(dbContext), IProductRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Products.AnyAsync(p => p.CompanyId == companyId && p.Code == code, cancellationToken);

}
