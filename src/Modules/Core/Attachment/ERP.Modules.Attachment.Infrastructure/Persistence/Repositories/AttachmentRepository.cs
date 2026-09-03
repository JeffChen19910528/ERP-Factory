using System.Runtime.CompilerServices;
using ERP.Modules.Attachment.Domain.Attachments;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Attachment.Infrastructure.Persistence.Repositories;

public sealed class AttachmentRepository(AttachmentDbContext dbContext) : EfRepository<AttachmentFile, Guid>(dbContext), IAttachmentRepository
{
    /// <summary>
    /// Records, per loaded aggregate instance, exactly which AttachmentVersion ids already existed in the
    /// database at load time - AddVersion() adds a brand-new owned-collection entry to an already-tracked
    /// aggregate (loaded once, then mutated in the same request), which is the same client-assigned-key
    /// ambiguity EF Core has for ImportBatch.Rows (see ImportBatchRepository's own doc comment): without
    /// this, EF Core cannot tell a newly-added version apart from a pre-existing one and would emit an
    /// UPDATE for a row that doesn't exist yet.
    /// </summary>
    private static readonly ConditionalWeakTable<AttachmentFile, HashSet<Guid>> LoadedVersionIds = new();

    public async override Task<AttachmentFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attachment = await dbContext.Attachments.Include(a => a.Versions).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (attachment is not null)
        {
            LoadedVersionIds.AddOrUpdate(attachment, attachment.Versions.Select(v => v.Id).ToHashSet());
        }

        return attachment;
    }

    public async Task<(IReadOnlyCollection<AttachmentFile> Items, int TotalCount)> GetByEntityAsync(
        Guid tenantId, Guid companyId, string entityType, Guid entityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        // Ordered/paged client-side after filtering: the filter (one Attachment's own EntityType+EntityId
        // scope) bounds the result set to a small, per-entity attachment list, and DateTimeOffset ordering
        // is not translatable by every EF Core provider (e.g. SQLite, used by this module's own tests) -
        // sidesteps that instead of coupling this query to SQL Server specifically.
        var matches = await dbContext.Attachments
            .Include(a => a.Versions)
            .Where(a => a.TenantId == tenantId && a.CompanyId == companyId && a.EntityType == entityType && a.EntityId == entityId)
            .ToListAsync(cancellationToken);

        var ordered = matches.OrderByDescending(a => a.CreatedAt).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return (items, ordered.Count);
    }

    public override void Update(AttachmentFile aggregate)
    {
        if (dbContext.Entry(aggregate).State == EntityState.Detached)
        {
            dbContext.Attachments.Update(aggregate);
            return;
        }

        LoadedVersionIds.TryGetValue(aggregate, out var knownVersionIds);

        foreach (var version in aggregate.Versions.Where(v => knownVersionIds is null || !knownVersionIds.Contains(v.Id)))
        {
            dbContext.Entry(version).State = EntityState.Added;
        }
    }

}
