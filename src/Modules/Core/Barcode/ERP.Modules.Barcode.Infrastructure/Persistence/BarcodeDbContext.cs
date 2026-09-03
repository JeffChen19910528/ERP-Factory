using Microsoft.EntityFrameworkCore;
using BarcodeDefinitionEntity = global::ERP.Modules.Barcode.Domain.Definitions.BarcodeDefinition;
using BarcodeTemplateEntity = global::ERP.Modules.Barcode.Domain.Templates.BarcodeTemplate;

namespace ERP.Modules.Barcode.Infrastructure.Persistence;

public sealed class BarcodeDbContext(DbContextOptions<BarcodeDbContext> options) : DbContext(options)
{
    public DbSet<BarcodeTemplateEntity> BarcodeTemplates => Set<BarcodeTemplateEntity>();

    public DbSet<BarcodeDefinitionEntity> BarcodeDefinitions => Set<BarcodeDefinitionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("barcode");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BarcodeDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
