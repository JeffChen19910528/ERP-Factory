using ERP.Modules.Organization.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Organization.Infrastructure.Persistence.Repositories;

public sealed class CompanyRepository(OrganizationDbContext dbContext) : EfRepository<Company, Guid>(dbContext), ICompanyRepository
{
    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.Companies.AnyAsync(c => c.Code == code.ToUpper(), cancellationToken);

    public Task<bool> BusinessNumberExistsAsync(string businessNumber, CancellationToken cancellationToken = default) =>
        dbContext.Companies.AnyAsync(c => c.BusinessNumber == businessNumber, cancellationToken);

    public Task<bool> TaxNumberExistsAsync(string taxNumber, CancellationToken cancellationToken = default) =>
        dbContext.Companies.AnyAsync(c => c.TaxNumber == taxNumber, cancellationToken);

}
