using Microsoft.EntityFrameworkCore;
using BarcodeTemplateAggregate = global::ERP.Modules.Barcode.Domain.Templates.BarcodeTemplate;
using IBarcodeTemplateRepository = global::ERP.Modules.Barcode.Domain.Templates.IBarcodeTemplateRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;

public sealed class BarcodeTemplateRepository(BarcodeDbContext dbContext) : EfRepository<BarcodeTemplateAggregate, Guid>(dbContext), IBarcodeTemplateRepository
{
    public async override Task<BarcodeTemplateAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.BarcodeTemplates.Include(t => t.Gs1Elements).FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

}
