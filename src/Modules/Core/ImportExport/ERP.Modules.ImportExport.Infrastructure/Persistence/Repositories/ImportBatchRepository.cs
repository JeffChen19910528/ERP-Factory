using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;

public sealed class ImportBatchRepository(ImportExportDbContext dbContext) : EfRepository<ImportBatch, Guid>(dbContext), IImportBatchRepository
{
    /// <summary>
    /// Records, per loaded aggregate instance, exactly which ImportBatchRow ids already existed in the
    /// database at load time - see Update()'s doc comment for why this is needed.
    /// </summary>
    private static readonly ConditionalWeakTable<ImportBatch, HashSet<Guid>> LoadedRowIds = new();

    public async override Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var batch = await dbContext.ImportBatches.Include(b => b.Rows).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (batch is not null)
        {
            LoadedRowIds.AddOrUpdate(batch, batch.Rows.Select(r => r.Id).ToHashSet());
        }

        return batch;
    }

    /// <summary>
    /// ImportBatch.Commit() adds brand-new ImportBatchRow ledger entries to an aggregate that is already
    /// tracked (loaded with zero rows, then mutated in the same request/DbContext) - unlike
    /// Reporting/Dashboard's own owned collections, which are only ever populated once, before their
    /// aggregate's first save. This is exactly the documented EF Core ambiguity around client-assigned
    /// keys: when a dependent entity reached only through navigation fix-up (never through an explicit
    /// Add()) already has a non-default key value, EF Core cannot tell whether it is new or pre-existing
    /// and defaults to treating it as an update - producing an UPDATE for a row that does not exist yet
    /// (observed as a spurious "0 rows affected" concurrency exception). Rows that genuinely existed
    /// before this call (e.g. RollbackImportBatchCommand mutating an existing row's IsRolledBack flag)
    /// must NOT be forced to Added - only rows absent from the load-time snapshot captured in
    /// GetByIdAsync are.
    /// </summary>
    public override void Update(ImportBatch aggregate)
    {
        if (dbContext.Entry(aggregate).State == EntityState.Detached)
        {
            dbContext.ImportBatches.Update(aggregate);
            return;
        }

        LoadedRowIds.TryGetValue(aggregate, out var knownRowIds);

        foreach (var row in aggregate.Rows.Where(r => knownRowIds is null || !knownRowIds.Contains(r.Id)))
        {
            dbContext.Entry(row).State = EntityState.Added;
        }
    }

}
