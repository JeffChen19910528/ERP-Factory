using Microsoft.EntityFrameworkCore;
using CustomerEntity = global::ERP.Modules.Customer.Domain.Customers.Customer;
using ICustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Customer.Infrastructure.Persistence.Repositories;

public sealed class CustomerRepository(CustomerDbContext dbContext) : EfRepository<CustomerEntity, Guid>(dbContext), ICustomerRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Customers.AnyAsync(c => c.CompanyId == companyId && c.Code == code, cancellationToken);

}
