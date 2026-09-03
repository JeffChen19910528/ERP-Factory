using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AssetClass = global::ERP.Modules.Finance.Domain.FixedAssets.AssetClass;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.UpdateAssetCategory;

public sealed record UpdateAssetCategoryCommand(
    Guid AssetCategoryId, string CategoryName, AssetClass AssetClass, Guid AssetAccountId, Guid? AccumulatedDepreciationAccountId,
    Guid? DepreciationExpenseAccountId, int? DefaultUsefulLifeMonths) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "AssetCategory";
    public string Action => "Update";
    public string? EntityId => AssetCategoryId.ToString();
}

public sealed class UpdateAssetCategoryCommandValidator : AbstractValidator<UpdateAssetCategoryCommand>
{
    public UpdateAssetCategoryCommandValidator()
    {
        RuleFor(x => x.AssetCategoryId).NotEmpty();
        RuleFor(x => x.CategoryName).NotEmpty();
        RuleFor(x => x.AssetAccountId).NotEmpty();
        RuleFor(x => x.DefaultUsefulLifeMonths).GreaterThan(0).When(x => x.DefaultUsefulLifeMonths.HasValue);
    }
}

public sealed class UpdateAssetCategoryCommandHandler(
    IAssetCategoryRepository categoryRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateAssetCategoryCommand>
{
    public async Task Handle(UpdateAssetCategoryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var category = await categoryRepository.GetByIdAsync(request.AssetCategoryId, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", request.AssetCategoryId);

        category.EnsureBelongsToCompany(companyId);

        await AssetCategoryAccountValidation.ValidateAssetAccountAsync(accountRepository, companyId, request.AssetAccountId, cancellationToken);

        if (request.AccumulatedDepreciationAccountId.HasValue)
        {
            await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                accountRepository, companyId, request.AccumulatedDepreciationAccountId.Value, cancellationToken);
        }

        if (request.DepreciationExpenseAccountId.HasValue)
        {
            await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                accountRepository, companyId, request.DepreciationExpenseAccountId.Value, cancellationToken);
        }

        category.Update(
            request.CategoryName, request.AssetClass, request.AssetAccountId, request.AccumulatedDepreciationAccountId,
            request.DepreciationExpenseAccountId, request.DefaultUsefulLifeMonths, currentUser.UserId);

        categoryRepository.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
