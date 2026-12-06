using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Definitions.Dtos;
using ERP.Modules.Barcode.Application.Definitions.Queries.SearchBarcodeDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.ReadStores;

public sealed class BarcodeDefinitionSearchReadStore(BarcodeDbContext dbContext) : IBarcodeDefinitionSearchReadStore
{
    public async Task<PagedResult<BarcodeDefinitionDto>> SearchAsync(SearchBarcodeDefinitionsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var definitions = dbContext.BarcodeDefinitions.AsNoTracking().Where(d => d.CompanyId == query.CompanyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            definitions = definitions.Where(d => d.EntityType == query.EntityType);
        }

        definitions = parameters.Sort switch
        {
            "entityType" => parameters.Descending ? definitions.OrderByDescending(d => d.EntityType) : definitions.OrderBy(d => d.EntityType),
            _ => definitions.OrderByDescending(d => d.CreatedAt)
        };

        var totalCount = await definitions.LongCountAsync(cancellationToken);

        var page = await definitions
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = page.Select(d => new BarcodeDefinitionDto(d.Id, d.EntityType, d.BarcodeTemplateId, d.IsDefault)).ToList();

        return new PagedResult<BarcodeDefinitionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
