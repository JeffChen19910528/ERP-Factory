using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Depreciation.Services;

/// <summary>
/// The only place a Depreciation Run ever creates a real accounting posting (docs/specifications/usecases/
/// finance/DepreciationManagement.md, Business Rule 10) - mirrors FixedAssetPostingService exactly: builds
/// VoucherLineRequest[], calls the pre-existing CreateVoucherCommand (VoucherType.Journal), then the
/// pre-existing VoucherPostingService.PostAsync directly. Depreciation never calls CreateJournalEntryCommand/
/// PostJournalEntryCommand itself anywhere, never writes to LedgerBalance. Never mutates a balance itself;
/// only ever returns a VoucherId reference.
/// </summary>
public sealed class DepreciationPostingService(ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    /// <summary>One Debit line per distinct Depreciation Expense Account touched, one Credit line per distinct
    /// Accumulated Depreciation Account touched, amounts summed per Account across potentially many Assets in
    /// one Run (Lifecycle - Post) - never one line pair per Asset.</summary>
    public static IReadOnlyList<VoucherLineRequest> BuildConsolidatedLines(
        IEnumerable<(Guid ExpenseAccountId, Guid AccumulatedAccountId, decimal Amount, Guid? CurrencyId)> assetPostings)
    {
        var postings = assetPostings.ToList();

        var debitLines = postings
            .GroupBy(p => p.ExpenseAccountId)
            .Select(g => new VoucherLineRequest(g.Key, g.Sum(p => p.Amount), 0m, g.First().CurrencyId, "Depreciation Expense"));

        var creditLines = postings
            .GroupBy(p => p.AccumulatedAccountId)
            .Select(g => new VoucherLineRequest(g.Key, 0m, g.Sum(p => p.Amount), g.First().CurrencyId, "Accumulated Depreciation"));

        return debitLines.Concat(creditLines).ToList();
    }

    public async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description, IReadOnlyList<VoucherLineRequest> lines,
        Guid actorId, CancellationToken cancellationToken)
    {
        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("DEPRECIATION_VOUCHER_NOT_FOUND", "The Voucher created for this Depreciation posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
