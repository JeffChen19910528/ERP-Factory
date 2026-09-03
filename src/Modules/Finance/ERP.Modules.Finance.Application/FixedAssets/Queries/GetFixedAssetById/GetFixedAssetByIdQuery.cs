using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Mapping;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetById;

public sealed record GetFixedAssetByIdQuery(Guid Id) : IQuery<FixedAssetDto>;

public sealed class GetFixedAssetByIdQueryHandler(IFixedAssetRepository assetRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetFixedAssetByIdQuery, FixedAssetDto>
{
    public async Task<FixedAssetDto> Handle(GetFixedAssetByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.Id);

        asset.EnsureBelongsToCompany(companyId);

        return asset.ToDto();
    }
}
