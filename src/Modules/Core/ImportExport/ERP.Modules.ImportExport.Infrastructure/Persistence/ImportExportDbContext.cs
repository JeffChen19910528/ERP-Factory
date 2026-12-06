using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence;

public sealed class ImportExportDbContext(DbContextOptions<ImportExportDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();

    public DbSet<ExportBatch> ExportBatches => Set<ExportBatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("importexport");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ImportExportDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
