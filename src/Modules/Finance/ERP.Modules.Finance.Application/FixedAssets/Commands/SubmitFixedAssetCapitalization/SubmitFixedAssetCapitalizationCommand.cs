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
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;

public sealed record SubmitFixedAssetCapitalizationCommand(Guid FixedAssetId, Guid FiscalPeriodId, DateOnly PostingDate, Guid? OffsetAccountId)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "SubmitCapitalization";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class SubmitFixedAssetCapitalizationCommandValidator : AbstractValidator<SubmitFixedAssetCapitalizationCommand>
{
    public SubmitFixedAssetCapitalizationCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

/// <summary>Starts a Workflow approval instance - mirrors SubmitSupplierInvoiceCommandHandler exactly, reusing
/// Finance's own pre-existing IWorkflowService unchanged (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Lifecycle - Capitalized).</summary>
public sealed class SubmitFixedAssetCapitalizationCommandHandler(
    IFixedAssetRepository assetRepository, IFiscalYearRepository fiscalYearRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitFixedAssetCapitalizationCommand>
{
    private const string DocumentType = "FixedAssetCapitalizationApproval";
    private const string TargetModule = "Finance.FixedAssetCapitalization";

    public async Task Handle(SubmitFixedAssetCapitalizationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        asset.SubmitForCapitalization(request.FiscalPeriodId, request.PostingDate, request.OffsetAccountId, currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, asset.Id.ToString(), cancellationToken);
        asset.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
