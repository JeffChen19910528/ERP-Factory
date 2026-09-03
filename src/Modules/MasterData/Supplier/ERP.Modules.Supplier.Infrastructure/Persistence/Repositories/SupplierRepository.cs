using Microsoft.EntityFrameworkCore;
using SupplierEntity = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;
using ISupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Supplier.Infrastructure.Persistence.Repositories;

public sealed class SupplierRepository(SupplierDbContext dbContext) : EfRepository<SupplierEntity, Guid>(dbContext), ISupplierRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Suppliers.AnyAsync(s => s.CompanyId == companyId && s.Code == code, cancellationToken);

}
