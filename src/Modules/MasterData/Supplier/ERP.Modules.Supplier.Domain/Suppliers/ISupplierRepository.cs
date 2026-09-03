using ERP.SharedKernel.Domain;

namespace ERP.Modules.Supplier.Domain.Suppliers;

public interface ISupplierRepository : IRepository<Supplier, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
