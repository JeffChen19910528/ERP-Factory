using ERP.SharedKernel.Domain;

namespace ERP.Modules.Customer.Domain.Customers;

public interface ICustomerRepository : IRepository<Customer, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
