using Microsoft.EntityFrameworkCore;
using BarcodeDefinitionAggregate = global::ERP.Modules.Barcode.Domain.Definitions.BarcodeDefinition;
using IBarcodeDefinitionRepository = global::ERP.Modules.Barcode.Domain.Definitions.IBarcodeDefinitionRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;

public sealed class BarcodeDefinitionRepository(BarcodeDbContext dbContext) : EfRepository<BarcodeDefinitionAggregate, Guid>(dbContext), IBarcodeDefinitionRepository
{
    public async Task<BarcodeDefinitionAggregate?> GetDefaultByEntityTypeAsync(Guid companyId, string entityType, CancellationToken cancellationToken = default) =>
        await dbContext.BarcodeDefinitions.FirstOrDefaultAsync(
            d => d.CompanyId == companyId && d.EntityType == entityType && d.IsDefault, cancellationToken);

    public async Task<bool> ExistsDefaultForEntityTypeAsync(Guid companyId, string entityType, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        await dbContext.BarcodeDefinitions.AnyAsync(
            d => d.CompanyId == companyId && d.EntityType == entityType && d.IsDefault && (excludeId == null || d.Id != excludeId),
            cancellationToken);

    public async Task<bool> AnyReferencingTemplateAsync(Guid barcodeTemplateId, CancellationToken cancellationToken = default) =>
        await dbContext.BarcodeDefinitions.AnyAsync(d => d.BarcodeTemplateId == barcodeTemplateId, cancellationToken);

}
