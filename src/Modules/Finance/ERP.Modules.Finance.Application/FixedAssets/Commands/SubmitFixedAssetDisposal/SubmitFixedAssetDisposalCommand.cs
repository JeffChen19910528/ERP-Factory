using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using DisposalKind = global::ERP.Modules.Finance.Domain.FixedAssets.DisposalKind;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetDisposal;

public sealed record SubmitFixedAssetDisposalCommand(
    Guid FixedAssetId, DisposalKind DisposalKind, decimal DisposalProceeds, string? Reason, Guid FiscalPeriodId, DateOnly PostingDate,
    Guid? OffsetAccountId, Guid GainLossAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "SubmitDisposal";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class SubmitFixedAssetDisposalCommandValidator : AbstractValidator<SubmitFixedAssetDisposalCommand>
{
    public SubmitFixedAssetDisposalCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.GainLossAccountId).NotEmpty();
        RuleFor(x => x.DisposalProceeds).GreaterThanOrEqualTo(0).When(x => x.DisposalKind == DisposalKind.Sale);
    }
}

/// <summary>Starts a Workflow approval instance for Disposal/Retirement - the caller declares the intended
/// outcome (DisposalKind) at Submit time (docs/specifications/usecases/finance/FixedAssetManagement.md,
/// Lifecycle - Disposed/Retired).</summary>
public sealed class SubmitFixedAssetDisposalCommandHandler(
    IFixedAssetRepository assetRepository, IFiscalYearRepository fiscalYearRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitFixedAssetDisposalCommand>
{
    private const string DocumentType = "FixedAssetDisposalApproval";
    private const string TargetModule = "Finance.FixedAssetDisposal";

    public async Task Handle(SubmitFixedAssetDisposalCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        asset.SubmitForDisposal(
            request.DisposalKind, request.DisposalProceeds, request.Reason, request.FiscalPeriodId, request.PostingDate,
            request.OffsetAccountId, request.GainLossAccountId, currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, asset.Id.ToString(), cancellationToken);
        asset.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
