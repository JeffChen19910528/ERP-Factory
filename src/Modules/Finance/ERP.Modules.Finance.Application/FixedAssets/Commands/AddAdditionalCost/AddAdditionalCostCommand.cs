using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.AddAdditionalCost;

public sealed record AddAdditionalCostCommand(Guid FixedAssetId, decimal Amount) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "AddAdditionalCost";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class AddAdditionalCostCommandValidator : AbstractValidator<AddAdditionalCostCommand>
{
    public AddAdditionalCostCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}

public sealed class AddAdditionalCostCommandHandler(IFixedAssetRepository assetRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<AddAdditionalCostCommand>
{
    public async Task Handle(AddAdditionalCostCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);
        asset.AddAdditionalCost(request.Amount, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
