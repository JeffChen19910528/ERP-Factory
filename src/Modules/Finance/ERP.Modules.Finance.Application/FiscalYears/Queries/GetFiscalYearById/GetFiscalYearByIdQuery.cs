using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FiscalYears.Dtos;
using ERP.Modules.Finance.Application.FiscalYears.Mapping;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Queries.GetFiscalYearById;

public sealed record GetFiscalYearByIdQuery(Guid Id) : IQuery<FiscalYearDto>;

public sealed class GetFiscalYearByIdQueryHandler(IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetFiscalYearByIdQuery, FiscalYearDto>
{
    public async Task<FiscalYearDto> Handle(GetFiscalYearByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.Id);

        fiscalYear.EnsureBelongsToCompany(companyId);

        return fiscalYear.ToDto();
    }
}
