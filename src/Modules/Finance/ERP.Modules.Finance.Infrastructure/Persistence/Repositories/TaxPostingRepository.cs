using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class TaxPostingRepository(FinanceDbContext dbContext)
    : EfRepository<TaxPostingAggregate, Guid>(dbContext), ITaxPostingRepository
{
    public async Task<TaxPostingAggregate?> GetPostedByIdempotencyKeyAsync(
        Guid companyId, string idempotencyKey, CancellationToken cancellationToken = default) =>
        await dbContext.TaxPostings.FirstOrDefaultAsync(
            p => p.CompanyId == companyId && p.PostedIdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(Guid companyId, string postingNumber, CancellationToken cancellationToken = default) =>
        await dbContext.TaxPostings.AnyAsync(p => p.CompanyId == companyId && p.PostingNumber == postingNumber, cancellationToken);

    public async Task<IReadOnlyList<string>> GetClaimedIdempotencyKeysAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.TaxPostings
            .Where(p => p.CompanyId == companyId && p.PostedIdempotencyKey != null)
            .Select(p => p.PostedIdempotencyKey!)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TaxPostingAggregate>> GetUnsettledPostedAsync(
        Guid companyId, Guid fiscalPeriodId, Guid taxProfileId, CancellationToken cancellationToken = default) =>
        await dbContext.TaxPostings
            .Where(p => p.CompanyId == companyId && p.FiscalPeriodId == fiscalPeriodId && p.TaxProfileId == taxProfileId
                        && p.Status == TaxPostingStatus.Posted && p.TaxSettlementId == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TaxPostingAggregate>> GetBySettlementIdAsync(Guid taxSettlementId, CancellationToken cancellationToken = default) =>
        await dbContext.TaxPostings.Where(p => p.TaxSettlementId == taxSettlementId).ToListAsync(cancellationToken);
}
