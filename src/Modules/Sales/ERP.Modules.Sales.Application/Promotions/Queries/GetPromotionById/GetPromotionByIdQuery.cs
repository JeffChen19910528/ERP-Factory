using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Promotions.Dtos;
using ERP.Modules.Sales.Application.Promotions.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Queries.GetPromotionById;

public sealed record GetPromotionByIdQuery(Guid PromotionId) : IQuery<PromotionDto>;

public sealed class GetPromotionByIdQueryHandler(PromotionRepository promotionRepository)
    : IRequestHandler<GetPromotionByIdQuery, PromotionDto>
{
    public async Task<PromotionDto> Handle(GetPromotionByIdQuery request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        return promotion.ToDto();
    }
}
