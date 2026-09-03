using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Mapping;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.Queries.GetYearEndClosingById;

public sealed record GetYearEndClosingByIdQuery(Guid Id) : IQuery<YearEndClosingDto>;

public sealed class GetYearEndClosingByIdQueryHandler(IYearEndClosingRepository yearEndClosingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetYearEndClosingByIdQuery, YearEndClosingDto>
{
    public async Task<YearEndClosingDto> Handle(GetYearEndClosingByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var yearEndClosing = await yearEndClosingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("YearEndClosing", request.Id);

        yearEndClosing.EnsureBelongsToCompany(companyId);

        return yearEndClosing.ToDto();
    }
}
