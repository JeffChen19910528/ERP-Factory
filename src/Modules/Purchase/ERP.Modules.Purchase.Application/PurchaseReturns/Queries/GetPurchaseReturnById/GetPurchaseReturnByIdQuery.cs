using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;
using ERP.Modules.Purchase.Application.PurchaseReturns.Mapping;
using ERP.Modules.Purchase.Application.PurchaseReturns.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Queries.GetPurchaseReturnById;

public sealed record GetPurchaseReturnByIdQuery(Guid PurchaseReturnId) : IQuery<PurchaseReturnDto>;

/// <summary>Verifies Company ownership before returning the record, applied from the start.</summary>
public sealed class GetPurchaseReturnByIdQueryHandler(IPurchaseReturnRepository purchaseReturnRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPurchaseReturnByIdQuery, PurchaseReturnDto>
{
    public async Task<PurchaseReturnDto> Handle(GetPurchaseReturnByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseReturn = await purchaseReturnRepository.GetByIdAsync(request.PurchaseReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseReturn", request.PurchaseReturnId);

        purchaseReturn.EnsureBelongsToCompany(companyId);

        return purchaseReturn.ToDto();
    }
}
