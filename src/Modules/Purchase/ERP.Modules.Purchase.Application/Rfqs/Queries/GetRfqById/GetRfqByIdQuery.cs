using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.Rfqs.Dtos;
using ERP.Modules.Purchase.Application.Rfqs.Mapping;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Queries.GetRfqById;

public sealed record GetRfqByIdQuery(Guid RfqId) : IQuery<RfqDto>;

/// <summary>Verifies Company ownership before returning the RFQ - see RfqCompanyGuard's own doc comment
/// for why this check is required on every load-by-id path (security review finding).</summary>
public sealed class GetRfqByIdQueryHandler(IRfqRepository rfqRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetRfqByIdQuery, RfqDto>
{
    public async Task<RfqDto> Handle(GetRfqByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);

        return rfq.ToDto();
    }
}
