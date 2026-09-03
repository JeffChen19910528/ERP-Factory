using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.ActivateAssetCategory;

public sealed record ActivateAssetCategoryCommand(Guid AssetCategoryId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "AssetCategory";
    public string Action => "Activate";
    public string? EntityId => AssetCategoryId.ToString();
}

public sealed class ActivateAssetCategoryCommandValidator : AbstractValidator<ActivateAssetCategoryCommand>
{
    public ActivateAssetCategoryCommandValidator() => RuleFor(x => x.AssetCategoryId).NotEmpty();
}

public sealed class ActivateAssetCategoryCommandHandler(
    IAssetCategoryRepository categoryRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ActivateAssetCategoryCommand>
{
    public async Task Handle(ActivateAssetCategoryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var category = await categoryRepository.GetByIdAsync(request.AssetCategoryId, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", request.AssetCategoryId);

        category.EnsureBelongsToCompany(companyId);
        category.Activate(currentUser.UserId);

        categoryRepository.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
