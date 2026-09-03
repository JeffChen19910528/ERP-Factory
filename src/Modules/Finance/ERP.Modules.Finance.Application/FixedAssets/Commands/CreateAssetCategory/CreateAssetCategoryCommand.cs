using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;
using AssetClass = global::ERP.Modules.Finance.Domain.FixedAssets.AssetClass;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.CreateAssetCategory;

public sealed record CreateAssetCategoryCommand(
    string CategoryCode, string CategoryName, AssetClass AssetClass, Guid AssetAccountId, Guid? AccumulatedDepreciationAccountId,
    Guid? DepreciationExpenseAccountId, int? DefaultUsefulLifeMonths) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "AssetCategory";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateAssetCategoryCommandValidator : AbstractValidator<CreateAssetCategoryCommand>
{
    public CreateAssetCategoryCommandValidator()
    {
        RuleFor(x => x.CategoryCode).NotEmpty();
        RuleFor(x => x.CategoryName).NotEmpty();
        RuleFor(x => x.AssetAccountId).NotEmpty();
        RuleFor(x => x.DefaultUsefulLifeMonths).GreaterThan(0).When(x => x.DefaultUsefulLifeMonths.HasValue);
    }
}

public sealed class CreateAssetCategoryCommandHandler(
    IAssetCategoryRepository categoryRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateAssetCategoryCommand, Guid>
{
    public async Task<Guid> Handle(CreateAssetCategoryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create an Asset Category.");

        if (await categoryRepository.ExistsWithCodeInCompanyAsync(companyId, request.CategoryCode, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "ASSET_CATEGORY_CODE_DUPLICATE", $"Category Code '{request.CategoryCode}' already exists in this Company.");
        }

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

        var category = AssetCategoryAggregate.Create(
            currentUser.TenantId, companyId, request.CategoryCode, request.CategoryName, request.AssetClass, request.AssetAccountId,
            request.AccumulatedDepreciationAccountId, request.DepreciationExpenseAccountId, request.DefaultUsefulLifeMonths,
            currentUser.UserId);

        categoryRepository.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}
