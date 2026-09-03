using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Mapping;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.Queries.GetPeriodClosingById;

public sealed record GetPeriodClosingByIdQuery(Guid Id) : IQuery<PeriodClosingDto>;

public sealed class GetPeriodClosingByIdQueryHandler(IPeriodClosingRepository periodClosingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPeriodClosingByIdQuery, PeriodClosingDto>
{
    public async Task<PeriodClosingDto> Handle(GetPeriodClosingByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var periodClosing = await periodClosingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("PeriodClosing", request.Id);

        periodClosing.EnsureBelongsToCompany(companyId);

        return periodClosing.ToDto();
    }
}
