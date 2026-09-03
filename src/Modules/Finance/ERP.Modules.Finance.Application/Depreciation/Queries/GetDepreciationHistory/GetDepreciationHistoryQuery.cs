using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Mapping;
using ERP.SharedKernel.Context;
using MediatR;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationHistory;

/// <summary>Every DepreciationSchedulePeriod across every Schedule (including a Superseded one) ever created
/// for one FixedAsset (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model).</summary>
public sealed record GetDepreciationHistoryQuery(Guid FixedAssetId) : IQuery<DepreciationHistoryDto>;

public sealed class GetDepreciationHistoryQueryHandler(IDepreciationScheduleRepository scheduleRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetDepreciationHistoryQuery, DepreciationHistoryDto>
{
    public async Task<DepreciationHistoryDto> Handle(GetDepreciationHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var schedules = await scheduleRepository.GetAllByFixedAssetIdAsync(request.FixedAssetId, cancellationToken);
        var owned = schedules.Where(s => s.CompanyId == companyId).Select(s => s.ToDto()).ToList();

        return new DepreciationHistoryDto(request.FixedAssetId, owned);
    }
}
