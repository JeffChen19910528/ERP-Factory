using Microsoft.EntityFrameworkCore;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;
using PostingRuleAggregate = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class PostingRuleRepository(FinanceDbContext dbContext) : EfRepository<PostingRuleAggregate, Guid>(dbContext), IPostingRuleRepository
{
    public async Task<PostingRuleAggregate?> GetActiveByEventAsync(
        Guid companyId, string eventType, string? direction, CancellationToken cancellationToken = default) =>
        await dbContext.PostingRules.FirstOrDefaultAsync(
            r => r.CompanyId == companyId && r.EventType == eventType && r.Direction == direction && r.IsActive, cancellationToken);

    public async Task<IReadOnlyList<PostingRuleAggregate>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.PostingRules.Where(r => r.CompanyId == companyId).ToListAsync(cancellationToken);

}
