using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Tax.Application.TaxProfiles.Dtos;
using ERP.Modules.Tax.Application.TaxProfiles.Mapping;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Queries.GetTaxProfileById;

public sealed record GetTaxProfileByIdQuery(Guid TaxProfileId) : IQuery<TaxProfileDto>;

public sealed class GetTaxProfileByIdQueryHandler(ITaxProfileRepository taxProfileRepository)
    : IRequestHandler<GetTaxProfileByIdQuery, TaxProfileDto>
{
    public async Task<TaxProfileDto> Handle(GetTaxProfileByIdQuery request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        return profile.ToDto();
    }
}
