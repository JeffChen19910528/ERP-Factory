using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Mapping;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetHistory;

/// <summary>Returns the three owned history collections for one Asset - the canonical Asset History
/// requirement (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain Model).</summary>
public sealed record GetFixedAssetHistoryQuery(Guid Id) : IQuery<FixedAssetHistoryDto>;

public sealed class GetFixedAssetHistoryQueryHandler(IFixedAssetRepository assetRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetFixedAssetHistoryQuery, FixedAssetHistoryDto>
{
    public async Task<FixedAssetHistoryDto> Handle(GetFixedAssetHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.Id);

        asset.EnsureBelongsToCompany(companyId);

        return asset.ToHistoryDto();
    }
}
