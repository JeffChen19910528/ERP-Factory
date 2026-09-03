using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Currency.Application.Currencies.Dtos;
using MediatR;

namespace ERP.Modules.Currency.Application.Currencies.Queries.SearchCurrencies;

public sealed record SearchCurrenciesQuery(Guid TenantId, PagedQueryParameters Parameters) : IQuery<PagedResult<CurrencyDto>>;

public interface ICurrencySearchReadStore
{
    Task<PagedResult<CurrencyDto>> SearchAsync(Guid tenantId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchCurrenciesQueryHandler(ICurrencySearchReadStore readStore)
    : IRequestHandler<SearchCurrenciesQuery, PagedResult<CurrencyDto>>
{
    public Task<PagedResult<CurrencyDto>> Handle(SearchCurrenciesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Parameters, cancellationToken);
}
