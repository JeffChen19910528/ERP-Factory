using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Mapping;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationScheduleById;

public sealed record GetDepreciationScheduleByIdQuery(Guid Id) : IQuery<DepreciationScheduleDto>;

public sealed class GetDepreciationScheduleByIdQueryHandler(IDepreciationScheduleRepository scheduleRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetDepreciationScheduleByIdQuery, DepreciationScheduleDto>
{
    public async Task<DepreciationScheduleDto> Handle(GetDepreciationScheduleByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var schedule = await scheduleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationSchedule", request.Id);
        schedule.EnsureBelongsToCompany(companyId);

        return schedule.ToDto();
    }
}
