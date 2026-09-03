using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Definitions.Dtos;
using MediatR;

namespace ERP.Modules.Barcode.Application.Definitions.Queries.SearchBarcodeDefinitions;

public sealed record SearchBarcodeDefinitionsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? EntityType) : IQuery<PagedResult<BarcodeDefinitionDto>>;

public interface IBarcodeDefinitionSearchReadStore
{
    Task<PagedResult<BarcodeDefinitionDto>> SearchAsync(SearchBarcodeDefinitionsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBarcodeDefinitionsQueryHandler(IBarcodeDefinitionSearchReadStore readStore)
    : IRequestHandler<SearchBarcodeDefinitionsQuery, PagedResult<BarcodeDefinitionDto>>
{
    public Task<PagedResult<BarcodeDefinitionDto>> Handle(SearchBarcodeDefinitionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
