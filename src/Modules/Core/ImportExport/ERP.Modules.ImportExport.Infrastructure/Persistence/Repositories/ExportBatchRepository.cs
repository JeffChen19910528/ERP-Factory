using ERP.Modules.ImportExport.Domain.ExportBatches;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;

public sealed class ExportBatchRepository(ImportExportDbContext dbContext) : EfRepository<ExportBatch, Guid>(dbContext), IExportBatchRepository
{
    public async override Task<ExportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.ExportBatches.Include(b => b.Parameters).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

}
