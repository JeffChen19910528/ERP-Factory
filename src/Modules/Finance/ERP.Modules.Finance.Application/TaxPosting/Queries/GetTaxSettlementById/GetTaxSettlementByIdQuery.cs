using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Mapping;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementById;

public sealed record GetTaxSettlementByIdQuery(Guid Id) : IQuery<TaxSettlementDto>;

public sealed class GetTaxSettlementByIdQueryHandler(ITaxSettlementRepository settlementRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxSettlementByIdQuery, TaxSettlementDto>
{
    public async Task<TaxSettlementDto> Handle(GetTaxSettlementByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to view a Tax Settlement.");

        var settlement = await settlementRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("TaxSettlement", request.Id);
        settlement.EnsureBelongsToCompany(companyId);

        return settlement.ToDto();
    }
}
