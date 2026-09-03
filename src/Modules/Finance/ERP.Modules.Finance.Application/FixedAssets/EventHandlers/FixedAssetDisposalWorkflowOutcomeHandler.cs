using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using DisposalKind = global::ERP.Modules.Finance.Domain.FixedAssets.DisposalKind;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Fixed Asset Disposal/Retirement -
/// mirrors FixedAssetCapitalizationWorkflowOutcomeHandler exactly. This is the only place FixedAsset.Dispose()/
/// Retire()/RejectDisposal() are called from - there is no public Dispose/Retire/RejectDisposal API endpoint.
/// Both terminal outcomes share one Submit/one posting call and differ only by which Status the outcome
/// handler sets, based on the DisposalKind staged at SubmitForDisposal time (docs/specifications/usecases/
/// finance/FixedAssetManagement.md, Lifecycle - Disposed/Retired).
///
/// ADDITIVE, Depreciation-sprint change: immediately after Dispose()/Retire() succeeds, calls the new
/// DepreciationScheduleSuspensionService.SuspendForAssetAsync - "Disposed/Retired assets cannot receive normal
/// future depreciation" (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle - Disposal/
/// Retirement suspension, Business Rule 9). No-ops if the Asset was never configured for Depreciation.
/// </summary>
public sealed class FixedAssetDisposalWorkflowOutcomeHandler(
    IFixedAssetRepository assetRepository, IAssetCategoryRepository categoryRepository, FixedAssetPostingService postingService,
    DepreciationScheduleSuspensionService depreciationScheduleSuspensionService, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.FixedAssetDisposal";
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

            var voucherId = await postingService.PostDisposalAsync(asset, category, SystemActorId, cancellationToken);

            if (asset.PendingDisposalKind == DisposalKind.Retirement)
            {
                asset.Retire(voucherId, SystemActorId);
            }
            else
            {
                asset.Dispose(voucherId, SystemActorId);
            }

            await depreciationScheduleSuspensionService.SuspendForAssetAsync(asset.Id, SystemActorId, cancellationToken);
        }
        else
        {
            asset.RejectDisposal(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
