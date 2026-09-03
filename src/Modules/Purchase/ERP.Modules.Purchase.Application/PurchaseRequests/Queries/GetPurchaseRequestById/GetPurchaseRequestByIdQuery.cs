using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.Modules.Purchase.Application.PurchaseRequests.Mapping;
using ERP.Modules.Purchase.Application.PurchaseRequests.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using PurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Queries.GetPurchaseRequestById;

public sealed record GetPurchaseRequestByIdQuery(Guid PurchaseRequestId) : IQuery<PurchaseRequestDto>;

/// <summary>Verifies Company ownership before returning the record - see PurchaseRequestCompanyGuard's own
/// doc comment (Phase 4.1 Purchase Security Hotfix, closing the Purchase Module Acceptance Review's
/// Critical finding).</summary>
public sealed class GetPurchaseRequestByIdQueryHandler(PurchaseRequestRepository purchaseRequestRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPurchaseRequestByIdQuery, PurchaseRequestDto>
{
    public async Task<PurchaseRequestDto> Handle(GetPurchaseRequestByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseRequest = await purchaseRequestRepository.GetByIdAsync(request.PurchaseRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseRequest", request.PurchaseRequestId);

        purchaseRequest.EnsureBelongsToCompany(companyId);

        return purchaseRequest.ToDto();
    }
}
