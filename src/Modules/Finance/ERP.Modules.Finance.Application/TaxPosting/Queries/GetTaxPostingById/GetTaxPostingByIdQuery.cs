using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Mapping;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxPostingById;

public sealed record GetTaxPostingByIdQuery(Guid Id) : IQuery<TaxPostingDto>;

public sealed class GetTaxPostingByIdQueryHandler(ITaxPostingRepository postingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxPostingByIdQuery, TaxPostingDto>
{
    public async Task<TaxPostingDto> Handle(GetTaxPostingByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to view a Tax Posting.");

        var posting = await postingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("TaxPosting", request.Id);
        posting.EnsureBelongsToCompany(companyId);

        return posting.ToDto();
    }
}
