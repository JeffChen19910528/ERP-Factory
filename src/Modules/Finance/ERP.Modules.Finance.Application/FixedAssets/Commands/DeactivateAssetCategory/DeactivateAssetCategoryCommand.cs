using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.DeactivateAssetCategory;

public sealed record DeactivateAssetCategoryCommand(Guid AssetCategoryId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "AssetCategory";
    public string Action => "Deactivate";
    public string? EntityId => AssetCategoryId.ToString();
}

public sealed class DeactivateAssetCategoryCommandValidator : AbstractValidator<DeactivateAssetCategoryCommand>
{
    public DeactivateAssetCategoryCommandValidator() => RuleFor(x => x.AssetCategoryId).NotEmpty();
}

public sealed class DeactivateAssetCategoryCommandHandler(
    IAssetCategoryRepository categoryRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivateAssetCategoryCommand>
{
    public async Task Handle(DeactivateAssetCategoryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var category = await categoryRepository.GetByIdAsync(request.AssetCategoryId, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", request.AssetCategoryId);

        category.EnsureBelongsToCompany(companyId);
        category.Deactivate(currentUser.UserId);

        categoryRepository.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
