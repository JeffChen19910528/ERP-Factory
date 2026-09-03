using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Mapping;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Queries.GetAssetCategoryById;

public sealed record GetAssetCategoryByIdQuery(Guid Id) : IQuery<AssetCategoryDto>;

public sealed class GetAssetCategoryByIdQueryHandler(IAssetCategoryRepository categoryRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetAssetCategoryByIdQuery, AssetCategoryDto>
{
    public async Task<AssetCategoryDto> Handle(GetAssetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var category = await categoryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", request.Id);

        category.EnsureBelongsToCompany(companyId);

        return category.ToDto();
    }
}
