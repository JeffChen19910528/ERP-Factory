using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class TaxAccountMappingRepository(FinanceDbContext dbContext)
    : EfRepository<TaxAccountMappingAggregate, Guid>(dbContext), ITaxAccountMappingRepository
{
    public async Task<TaxAccountMappingAggregate?> GetActiveAsync(
        Guid companyId, Guid taxProfileId, TaxDirection direction, CancellationToken cancellationToken = default) =>
        await dbContext.TaxAccountMappings.FirstOrDefaultAsync(
            m => m.CompanyId == companyId && m.TaxProfileId == taxProfileId && m.Direction == direction && m.IsActive, cancellationToken);

    public async Task<bool> ExistsAsync(
        Guid companyId, Guid taxProfileId, TaxDirection direction, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        await dbContext.TaxAccountMappings.AnyAsync(
            m => m.CompanyId == companyId && m.TaxProfileId == taxProfileId && m.Direction == direction
                 && (excludeId == null || m.Id != excludeId), cancellationToken);
}
