using ERP.SharedKernel.Domain;

namespace ERP.Modules.Product.Domain.Products;

public interface IProductRepository : IRepository<Product, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
