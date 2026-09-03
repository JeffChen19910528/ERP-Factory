using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AssetCategoryStatus = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategoryStatus;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.CreateFixedAsset;

public sealed record CreateFixedAssetCommand(
    string AssetName, Guid AssetCategoryId, Guid? WarehouseLocationId, string? LocationDescription, Guid? DepartmentId,
    string? CustodianName, string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateFixedAssetCommandValidator : AbstractValidator<CreateFixedAssetCommand>
{
    public CreateFixedAssetCommandValidator()
    {
        RuleFor(x => x.AssetName).NotEmpty();
        RuleFor(x => x.AssetCategoryId).NotEmpty();
    }
}

public sealed class CreateFixedAssetCommandHandler(
    IFixedAssetRepository assetRepository, IAssetCategoryRepository categoryRepository, IAssetNumberGenerator assetNumberGenerator,
    IDepartmentValidationService departmentValidationService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateFixedAssetCommand, Guid>
{
    public async Task<Guid> Handle(CreateFixedAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Fixed Asset.");

        var category = await categoryRepository.GetByIdAsync(request.AssetCategoryId, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", request.AssetCategoryId);

        category.EnsureBelongsToCompany(companyId);

        if (category.Status != AssetCategoryStatus.Active)
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_CATEGORY_INACTIVE", "A new Fixed Asset cannot be created against an Inactive Asset Category.");
        }

        if (request.DepartmentId.HasValue)
        {
            var department = await departmentValidationService.GetAsync(request.DepartmentId.Value, cancellationToken);
            if (!department.Exists)
            {
                throw new DomainException("DEPARTMENT_NOT_FOUND", "The referenced Department does not exist.");
            }

            if (!department.IsActive)
            {
                throw new BusinessRuleViolationException("DEPARTMENT_NOT_ACTIVE", "Department must be Active.");
            }
        }

        var assetNumber = await assetNumberGenerator.NextAsync(companyId, cancellationToken);

        if (await assetRepository.ExistsWithNumberInCompanyAsync(companyId, assetNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_NUMBER_DUPLICATE", $"Asset Number '{assetNumber}' already exists in this Company.");
        }

        var asset = FixedAssetAggregate.Create(
            currentUser.TenantId, companyId, assetNumber, request.AssetName, request.AssetCategoryId, request.WarehouseLocationId,
            request.LocationDescription, request.DepartmentId, request.CustodianName, request.Remark, currentUser.UserId);

        assetRepository.Add(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return asset.Id;
    }
}
