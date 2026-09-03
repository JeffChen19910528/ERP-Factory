using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Fixed Asset Capitalization -
/// mirrors SupplierInvoiceWorkflowOutcomeHandler exactly. This is the only place FixedAsset.Capitalize()/
/// RejectCapitalization() are called from - there is no public Capitalize/RejectCapitalization API endpoint
/// (docs/specifications/usecases/finance/FixedAssetManagement.md, Lifecycle - Capitalized).
/// </summary>
public sealed class FixedAssetCapitalizationWorkflowOutcomeHandler(
    IFixedAssetRepository assetRepository, IAssetCategoryRepository categoryRepository, FixedAssetPostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.FixedAssetCapitalization";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var asset = await assetRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (asset is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var category = await categoryRepository.GetByIdAsync(asset.AssetCategoryId, cancellationToken)
                ?? throw new EntityNotFoundException("AssetCategory", asset.AssetCategoryId);

            var voucherId = await postingService.PostCapitalizationAsync(asset, category, SystemActorId, cancellationToken);

            asset.Capitalize(voucherId, SystemActorId);
        }
        else
        {
            asset.RejectCapitalization(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
