using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;
using ERP.Modules.Purchase.Application.GoodsReceipts.Mapping;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Queries.GetGoodsReceiptById;

public sealed record GetGoodsReceiptByIdQuery(Guid GoodsReceiptId) : IQuery<GoodsReceiptDto>;

/// <summary>Verifies Company ownership before returning the record, applied from the start (mirrors every
/// prior Purchase document's own precedent).</summary>
public sealed class GetGoodsReceiptByIdQueryHandler(IGoodsReceiptRepository goodsReceiptRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetGoodsReceiptByIdQuery, GoodsReceiptDto>
{
    public async Task<GoodsReceiptDto> Handle(GetGoodsReceiptByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);

        return receipt.ToDto();
    }
}
