using ERP.BuildingBlocks.Application.Queries;
using ERP.SharedKernel.Exceptions;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Queries.GetPrice;

/// <summary>Public read other modules (Sales/Purchase) will call once they exist to resolve a Product's price for a given quantity.</summary>
public sealed record GetPriceQuery(Guid PriceListId, Guid ProductId, decimal Quantity) : IQuery<decimal>;

public sealed class GetPriceQueryHandler(PriceListRepository priceListRepository) : IRequestHandler<GetPriceQuery, decimal>
{
    public async Task<decimal> Handle(GetPriceQuery request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        var item = priceList.GetPrice(request.ProductId, request.Quantity)
            ?? throw new EntityNotFoundException("PriceListItem", request.ProductId);

        return item.UnitPrice;
    }
}
