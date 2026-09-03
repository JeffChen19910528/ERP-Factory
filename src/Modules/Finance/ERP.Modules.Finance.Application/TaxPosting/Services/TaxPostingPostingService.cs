using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingCalculationService = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingCalculationService;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.TaxPosting.Services;

/// <summary>
/// The only place a Tax Posting or a Tax Settlement ever creates a real accounting posting - mirrors
/// ExchangeDifferencePostingService exactly: builds VoucherLineRequest[], calls the pre-existing
/// CreateVoucherCommand (VoucherType.Journal), then the pre-existing VoucherPostingService.PostAsync directly.
/// Tax Posting never calls CreateJournalEntryCommand/PostJournalEntryCommand itself anywhere, never writes to
/// LedgerBalance. Only ever returns a VoucherId reference.
///
/// The contra side of a Tax Posting is the source document Line's own Account (its Expense/Revenue Account
/// posted at Approve time) - not the Invoice's own Payable/Receivable Account. AP/AR already book the Line's
/// full (tax-inclusive) Amount to that Account against Payable/Receivable; Tax Posting reclassifies the tax
/// portion out of that Account into the configured Tax Account, which is why it debits/credits the Line's own
/// Account rather than ever touching Payable/Receivable.
/// </summary>
public sealed class TaxPostingPostingService(
    ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    public async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description, TaxDirection direction, Guid taxAccountId,
        Guid contraAccountId, decimal taxAmount, Guid? currencyId, Guid actorId, CancellationToken cancellationToken)
    {
        var directionAmounts = TaxPostingCalculationService.BuildPostingDirection(direction, taxAmount);
        if (!directionAmounts.PostsAnything)
        {
            throw new DomainException("TAX_POSTING_NOTHING_TO_POST", "There is no Tax Amount to post.");
        }

        var lines = new List<VoucherLineRequest>
        {
            new(taxAccountId, directionAmounts.TaxAccountDebit, directionAmounts.TaxAccountCredit, currencyId, "Tax Posting"),
            new(contraAccountId, directionAmounts.ContraDebit, directionAmounts.ContraCredit, currencyId, "Tax Posting - Contra")
        };

        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("TAX_POSTING_VOUCHER_NOT_FOUND", "The Voucher created for this Tax Posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }

    /// <summary>One consolidated Voucher for a Tax Settlement: clears the accumulated Input/Output Tax
    /// Accounts included in the settlement down to zero, netting the difference to the configured clearing
    /// Account.</summary>
    public async Task<Guid> SettleAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description, Guid inputTaxAccountId, Guid outputTaxAccountId,
        decimal totalInputTax, decimal totalOutputTax, Guid clearingAccountId, Guid actorId, CancellationToken cancellationToken)
    {
        var lines = new List<VoucherLineRequest>();

        // Clear the accumulated Input Tax (an asset - normally debit-balanced) down to zero: credit it.
        if (totalInputTax > 0m)
        {
            lines.Add(new VoucherLineRequest(inputTaxAccountId, 0m, totalInputTax, null, "Tax Settlement - clear Input Tax"));
        }

        // Clear the accumulated Output Tax (a liability - normally credit-balanced) down to zero: debit it.
        if (totalOutputTax > 0m)
        {
            lines.Add(new VoucherLineRequest(outputTaxAccountId, totalOutputTax, 0m, null, "Tax Settlement - clear Output Tax"));
        }

        var netAmount = totalOutputTax - totalInputTax;
        if (netAmount > 0m)
        {
            // Net payable: credit the clearing Account for the remaining liability.
            lines.Add(new VoucherLineRequest(clearingAccountId, 0m, netAmount, null, "Tax Settlement - net payable"));
        }
        else if (netAmount < 0m)
        {
            // Net refundable/reclaimable: debit the clearing Account for the remaining asset.
            lines.Add(new VoucherLineRequest(clearingAccountId, -netAmount, 0m, null, "Tax Settlement - net refundable"));
        }

        if (lines.Count < 2)
        {
            throw new DomainException("TAX_SETTLEMENT_NOTHING_TO_SETTLE", "There is no accumulated Tax to settle.");
        }

        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("TAX_SETTLEMENT_VOUCHER_NOT_FOUND", "The Voucher created for this Tax Settlement could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
