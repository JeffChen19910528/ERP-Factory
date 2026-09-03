using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.PriceList.Application.PriceLists.Dtos;
using ERP.Modules.PriceList.Application.PriceLists.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Queries.GetPriceListById;

public sealed record GetPriceListByIdQuery(Guid PriceListId) : IQuery<PriceListDto>;

public sealed class GetPriceListByIdQueryHandler(PriceListRepository priceListRepository)
    : IRequestHandler<GetPriceListByIdQuery, PriceListDto>
{
    public async Task<PriceListDto> Handle(GetPriceListByIdQuery request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        return priceList.ToDto();
    }
}
