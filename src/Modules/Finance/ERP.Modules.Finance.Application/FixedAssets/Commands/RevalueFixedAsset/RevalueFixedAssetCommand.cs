using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.RevalueFixedAsset;

public sealed record RevalueFixedAssetCommand(Guid FixedAssetId, decimal NewValue, string? Reason, string? AppraisedBy)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "Revalue";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class RevalueFixedAssetCommandValidator : AbstractValidator<RevalueFixedAssetCommand>
{
    public RevalueFixedAssetCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.NewValue).GreaterThanOrEqualTo(0);
    }
}

public sealed class RevalueFixedAssetCommandHandler(IFixedAssetRepository assetRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<RevalueFixedAssetCommand>
{
    public async Task Handle(RevalueFixedAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);
        asset.Revalue(request.NewValue, request.Reason, request.AppraisedBy, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
