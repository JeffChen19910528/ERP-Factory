using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using RfqEntity = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

public sealed class RfqRepository(PurchaseDbContext dbContext) : EfRepository<RfqEntity, Guid>(dbContext), IRfqRepository
{
    /// <summary>
    /// Records, per loaded aggregate instance, exactly which RfqSupplierInvitation ids already existed at
    /// load time. InviteSupplier/RemoveSupplier add/remove owned-collection entries on an already-tracked
    /// aggregate (loaded once, then mutated within the same request) - the same client-assigned-key
    /// ambiguity Attachment's own AttachmentRepository documents for AttachmentVersion: without this, EF
    /// Core cannot tell a newly-invited supplier apart from a pre-existing one and would emit an UPDATE for
    /// a row that doesn't exist yet. Lines/SourceRequests need no such tracking - they are only ever
    /// populated once, at Create (or Revision replay), before the aggregate's first save, matching
    /// PurchaseRequestLine's own simpler baseline case.
    /// </summary>
    private static readonly ConditionalWeakTable<RfqEntity, HashSet<Guid>> LoadedSupplierInvitationIds = new();

    public async override Task<RfqEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rfq = await dbContext.Rfqs
            .Include(r => r.Lines)
            .Include(r => r.SourceRequests)
            .Include(r => r.Suppliers)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (rfq is not null)
        {
            LoadedSupplierInvitationIds.AddOrUpdate(rfq, rfq.Suppliers.Select(s => s.Id).ToHashSet());
        }

        return rfq;
    }

    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Rfqs.AnyAsync(r => r.CompanyId == companyId && r.Code == code, cancellationToken);

    public override void Update(RfqEntity aggregate)
    {
        if (dbContext.Entry(aggregate).State == EntityState.Detached)
        {
            dbContext.Rfqs.Update(aggregate);
            return;
        }

        LoadedSupplierInvitationIds.TryGetValue(aggregate, out var knownIds);

        foreach (var invitation in aggregate.Suppliers.Where(s => knownIds is null || !knownIds.Contains(s.Id)))
        {
            dbContext.Entry(invitation).State = EntityState.Added;
        }
    }

}
