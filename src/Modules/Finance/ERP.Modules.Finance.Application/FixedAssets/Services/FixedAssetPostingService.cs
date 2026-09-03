using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.FixedAssets.Services;

/// <summary>
/// The only place a Fixed Asset ever creates a real accounting posting (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Business Rule 10) - builds VoucherLineRequest[], calls the pre-existing
/// CreateVoucherCommand (VoucherType.Journal), then the pre-existing VoucherPostingService.PostAsync
/// directly, exactly the shape AccountsPayablePostingService already established. Fixed Asset never calls
/// CreateJournalEntryCommand/PostJournalEntryCommand itself anywhere, never writes to LedgerBalance. Never
/// mutates a balance itself; only ever returns a VoucherId reference.
///
/// ADDITIVE, Depreciation-sprint change (docs/specifications/usecases/finance/DepreciationManagement.md,
/// Integration Points - "Fixed Asset Disposal netting"): PostDisposalAsync now nets Accumulated Depreciation
/// out of book value via the new, Depreciation-owned IAccumulatedDepreciationQuery - a thin, same-module,
/// same-schema read, not an HTTP hop, exactly like this method already reads ISupplierInvoiceRepository
/// directly. An Asset with no Depreciation Schedule at all returns 0, falling back to today's exact existing
/// behavior - fully backward compatible with every already-shipped Fixed Asset Disposal test.
/// </summary>
public sealed class FixedAssetPostingService(
    ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService, IAccountRepository accountRepository,
    ISupplierInvoiceRepository supplierInvoiceRepository, IAccumulatedDepreciationQuery accumulatedDepreciationQuery)
{
    /// <summary>Debit AssetCategory.AssetAccountId / Credit either the linked SupplierInvoice's own
    /// PayableAccountId (if SupplierInvoiceId is set) or the Submit-time staged PendingOffsetAccountId, for
    /// CapitalizedCost (Lifecycle - Capitalized). FiscalPeriodId/PostingDate/OffsetAccountId are read from the
    /// asset's own Pending* staging fields, set at SubmitForCapitalization time.</summary>
    public async Task<Guid> PostCapitalizationAsync(FixedAssetAggregate asset, AssetCategoryAggregate category, Guid actorId, CancellationToken cancellationToken)
    {
        var fiscalPeriodId = asset.PendingFiscalPeriodId
            ?? throw new DomainException("FIXED_ASSET_FISCAL_PERIOD_MISSING", "No Fiscal Period was staged for this Capitalization.");
        var postingDate = asset.PendingPostingDate
            ?? throw new DomainException("FIXED_ASSET_POSTING_DATE_MISSING", "No Posting Date was staged for this Capitalization.");

        var assetAccount = await AssetCategoryAccountValidation.ValidateAssetAccountAsync(
            accountRepository, asset.CompanyId, category.AssetAccountId, cancellationToken);

        Guid creditAccountId;
        if (asset.SupplierInvoiceId.HasValue)
        {
            var invoice = await supplierInvoiceRepository.GetByIdAsync(asset.SupplierInvoiceId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("SupplierInvoice", asset.SupplierInvoiceId.Value);

            if (invoice.CompanyId != asset.CompanyId)
            {
                throw new EntityNotFoundException("SupplierInvoice", asset.SupplierInvoiceId.Value);
            }

            creditAccountId = invoice.PayableAccountId;
        }
        else if (asset.PendingOffsetAccountId.HasValue && asset.PendingOffsetAccountId.Value != Guid.Empty)
        {
            var offsetAccount = await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                accountRepository, asset.CompanyId, asset.PendingOffsetAccountId.Value, cancellationToken);
            creditAccountId = offsetAccount.Id;
        }
        else
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_OFFSET_ACCOUNT_REQUIRED",
                "An Offset Account is required to Capitalize a Fixed Asset with no linked Supplier Invoice.");
        }

        var lines = new List<VoucherLineRequest>
        {
            new(assetAccount.Id, asset.CapitalizedCost, 0m, asset.CurrencyId, $"Capitalization of {asset.AssetNumber}"),
            new(creditAccountId, 0m, asset.CapitalizedCost, asset.CurrencyId, $"Capitalization of {asset.AssetNumber}")
        };

        return await PostAsync($"FA-CAP-{asset.AssetNumber}", postingDate, fiscalPeriodId, $"Capitalization of Fixed Asset {asset.AssetNumber}", lines, actorId, cancellationToken);
    }

    /// <summary>Credit AssetCategory.AssetAccountId for the full CapitalizedCost (removing the asset from the
    /// books), Debit AssetCategory.AccumulatedDepreciationAccountId for any Accumulated Depreciation already
    /// Posted against this Asset (removing it from the books alongside the Asset Account - the standard
    /// disposal accounting shape, docs/specifications/usecases/finance/DepreciationManagement.md, Integration
    /// Points), Debit OffsetAccountId for DisposalProceeds (when positive), and Debit/Credit GainLossAccountId
    /// for the difference between proceeds and net book value - omitted when proceeds equal net book value.
    /// Book value nets out Accumulated Depreciation via IAccumulatedDepreciationQuery - an Asset never
    /// configured for Depreciation queries 0, falling back to the full-CapitalizedCost behavior this method
    /// used before the Depreciation sprint (Lifecycle - Disposed/Retired).</summary>
    public async Task<Guid> PostDisposalAsync(FixedAssetAggregate asset, AssetCategoryAggregate category, Guid actorId, CancellationToken cancellationToken)
    {
        var fiscalPeriodId = asset.PendingFiscalPeriodId
            ?? throw new DomainException("FIXED_ASSET_FISCAL_PERIOD_MISSING", "No Fiscal Period was staged for this Disposal.");
        var postingDate = asset.PendingPostingDate
            ?? throw new DomainException("FIXED_ASSET_POSTING_DATE_MISSING", "No Posting Date was staged for this Disposal.");

        var accumulatedDepreciation = await accumulatedDepreciationQuery.GetAsOfAsync(asset.CompanyId, asset.Id, postingDate, cancellationToken);

        var assetAccount = await AssetCategoryAccountValidation.ValidateAssetAccountAsync(
            accountRepository, asset.CompanyId, category.AssetAccountId, cancellationToken);

        var bookValue = (asset.CapitalizedCostAsPosted ?? asset.CapitalizedCost) - accumulatedDepreciation;
        var proceeds = asset.PendingDisposalProceeds ?? 0m;

        var lines = new List<VoucherLineRequest> { new(assetAccount.Id, 0m, asset.CapitalizedCostAsPosted ?? asset.CapitalizedCost, asset.CurrencyId, $"Disposal of {asset.AssetNumber}") };

        if (accumulatedDepreciation > 0)
        {
            if (category.AccumulatedDepreciationAccountId is null)
            {
                throw new BusinessRuleViolationException(
                    "DEPRECIATION_ACCOUNTS_NOT_CONFIGURED", "The Asset Category has no Accumulated Depreciation Account configured to net against Disposal.");
            }

            var accumulatedDepreciationAccount = await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                accountRepository, asset.CompanyId, category.AccumulatedDepreciationAccountId.Value, cancellationToken);

            lines.Add(new VoucherLineRequest(
                accumulatedDepreciationAccount.Id, accumulatedDepreciation, 0m, asset.CurrencyId, $"Accumulated Depreciation removed on Disposal of {asset.AssetNumber}"));
        }

        if (proceeds > 0)
        {
            if (!asset.PendingOffsetAccountId.HasValue || asset.PendingOffsetAccountId.Value == Guid.Empty)
            {
                throw new BusinessRuleViolationException(
                    "FIXED_ASSET_OFFSET_ACCOUNT_REQUIRED", "An Offset Account is required when Disposal Proceeds are greater than zero.");
            }

            var offsetAccount = await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                accountRepository, asset.CompanyId, asset.PendingOffsetAccountId.Value, cancellationToken);

            lines.Add(new VoucherLineRequest(offsetAccount.Id, proceeds, 0m, asset.CurrencyId, $"Disposal proceeds for {asset.AssetNumber}"));
        }

        var difference = bookValue - proceeds;
        if (difference != 0m)
        {
            var gainLossAccountId = asset.PendingGainLossAccountId
                ?? throw new BusinessRuleViolationException(
                    "FIXED_ASSET_GAIN_LOSS_ACCOUNT_REQUIRED", "A Gain/Loss Account is required when Disposal Proceeds differ from Capitalized Cost.");

            var gainLossAccount = await AssetCategoryAccountValidation.ValidateGainLossAccountAsync(
                accountRepository, asset.CompanyId, gainLossAccountId, cancellationToken);

            lines.Add(
                difference > 0
                    ? new VoucherLineRequest(gainLossAccount.Id, difference, 0m, asset.CurrencyId, $"Loss on disposal of {asset.AssetNumber}")
                    : new VoucherLineRequest(gainLossAccount.Id, 0m, -difference, asset.CurrencyId, $"Gain on disposal of {asset.AssetNumber}"));
        }

        return await PostAsync($"FA-DISP-{asset.AssetNumber}", postingDate, fiscalPeriodId, $"Disposal of Fixed Asset {asset.AssetNumber}", lines, actorId, cancellationToken);
    }

    private async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description, IReadOnlyList<VoucherLineRequest> lines,
        Guid actorId, CancellationToken cancellationToken)
    {
        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("FIXED_ASSET_VOUCHER_NOT_FOUND", "The Voucher created for this Fixed Asset posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
