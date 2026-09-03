using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Promotions.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.Promotions.Queries.SearchPromotions;

public sealed record SearchPromotionsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, string? Code, string? PromotionType) : IQuery<PagedResult<PromotionDto>>;

public interface IPromotionSearchReadStore
{
    Task<PagedResult<PromotionDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, string? code, string? promotionType,
        CancellationToken cancellationToken = default);
}

public sealed class SearchPromotionsQueryHandler(IPromotionSearchReadStore readStore)
    : IRequestHandler<SearchPromotionsQuery, PagedResult<PromotionDto>>
{
    public Task<PagedResult<PromotionDto>> Handle(SearchPromotionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, request.Code, request.PromotionType, cancellationToken);
}
