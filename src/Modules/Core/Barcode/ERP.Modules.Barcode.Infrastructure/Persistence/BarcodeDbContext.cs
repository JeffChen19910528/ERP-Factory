using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using BarcodeDefinitionEntity = global::ERP.Modules.Barcode.Domain.Definitions.BarcodeDefinition;
using BarcodeTemplateEntity = global::ERP.Modules.Barcode.Domain.Templates.BarcodeTemplate;

namespace ERP.Modules.Barcode.Infrastructure.Persistence;

public sealed class BarcodeDbContext(DbContextOptions<BarcodeDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<BarcodeTemplateEntity> BarcodeTemplates => Set<BarcodeTemplateEntity>();

    public DbSet<BarcodeDefinitionEntity> BarcodeDefinitions => Set<BarcodeDefinitionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("barcode");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BarcodeDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
