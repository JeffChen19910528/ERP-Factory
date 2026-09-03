using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Templates.Dtos;
using ERP.Modules.Barcode.Domain.Templates;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Queries.SearchBarcodeTemplates;

public sealed record SearchBarcodeTemplatesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, BarcodeSymbology? Symbology, BarcodeTemplateStatus? Status) : IQuery<PagedResult<BarcodeTemplateDto>>;

public interface IBarcodeTemplateSearchReadStore
{
    Task<PagedResult<BarcodeTemplateDto>> SearchAsync(SearchBarcodeTemplatesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBarcodeTemplatesQueryHandler(IBarcodeTemplateSearchReadStore readStore)
    : IRequestHandler<SearchBarcodeTemplatesQuery, PagedResult<BarcodeTemplateDto>>
{
    public Task<PagedResult<BarcodeTemplateDto>> Handle(SearchBarcodeTemplatesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
