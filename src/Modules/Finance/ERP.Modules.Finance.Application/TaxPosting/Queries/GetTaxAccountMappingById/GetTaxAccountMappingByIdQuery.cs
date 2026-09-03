using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Mapping;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxAccountMappingById;

public sealed record GetTaxAccountMappingByIdQuery(Guid Id) : IQuery<TaxAccountMappingDto>;

public sealed class GetTaxAccountMappingByIdQueryHandler(ITaxAccountMappingRepository mappingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxAccountMappingByIdQuery, TaxAccountMappingDto>
{
    public async Task<TaxAccountMappingDto> Handle(GetTaxAccountMappingByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to view a Tax Account Mapping.");

        var mapping = await mappingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("TaxAccountMapping", request.Id);
        mapping.EnsureBelongsToCompany(companyId);

        return mapping.ToDto();
    }
}
