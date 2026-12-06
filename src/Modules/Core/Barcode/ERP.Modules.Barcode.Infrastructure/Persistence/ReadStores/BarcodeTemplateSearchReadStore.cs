using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Templates.Dtos;
using ERP.Modules.Barcode.Application.Templates.Queries.SearchBarcodeTemplates;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.ReadStores;

public sealed class BarcodeTemplateSearchReadStore(BarcodeDbContext dbContext) : IBarcodeTemplateSearchReadStore
{
    public async Task<PagedResult<BarcodeTemplateDto>> SearchAsync(SearchBarcodeTemplatesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var templates = dbContext.BarcodeTemplates.AsNoTracking().Include(t => t.Gs1Elements).Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.Symbology.HasValue)
        {
            templates = templates.Where(t => t.Symbology == query.Symbology.Value);
        }

        if (query.Status.HasValue)
        {
            templates = templates.Where(t => t.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            templates = templates.Where(t => t.Name.Contains(keyword));
        }

        templates = parameters.Sort switch
        {
            "name" => parameters.Descending ? templates.OrderByDescending(t => t.Name) : templates.OrderBy(t => t.Name),
            _ => templates.OrderByDescending(t => t.CreatedAt)
        };

        var totalCount = await templates.LongCountAsync(cancellationToken);

        var page = await templates
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = page.Select(t => new BarcodeTemplateDto(
            t.Id, t.Name, t.Symbology.ToString(), t.FormatPattern, t.Status.ToString(), t.Remark,
            t.Gs1Elements.OrderBy(e => e.Order).Select(e => new Gs1ElementDefinitionDto(
                e.Id, e.ApplicationIdentifier, e.FieldName, e.Order, e.IsFixedLength, e.FixedLength)).ToArray())).ToList();

        return new PagedResult<BarcodeTemplateDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
