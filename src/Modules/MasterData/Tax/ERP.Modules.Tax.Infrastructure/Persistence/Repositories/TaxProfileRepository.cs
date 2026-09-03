using ERP.Modules.Tax.Domain.TaxProfiles;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public sealed class TaxProfileRepository(TaxDbContext dbContext) : EfRepository<TaxProfile, Guid>(dbContext), ITaxProfileRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.TaxProfiles.AnyAsync(t => t.CompanyId == companyId && t.Code == code, cancellationToken);

}
