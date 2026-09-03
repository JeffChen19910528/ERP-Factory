using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Services;

/// <summary>
/// The only place a Customer Invoice/Note ever creates a real accounting posting (docs/specifications/
/// usecases/finance/AccountsReceivable.md, Business Rule 5/8) - "AR creates accounting vouchers through
/// Finance's own existing services" literally: builds VoucherLineRequest[], calls the pre-existing
/// CreateVoucherCommand (VoucherType.Journal), then the pre-existing VoucherPostingService.PostAsync
/// directly - posting the Voucher immediately from Draft, skipping Voucher's own Submit/Workflow-approval
/// step entirely, since the Customer Invoice's/Note's own approval is what authorized this (the same
/// Draft-predecessor path Voucher.Post already supports for its own system-generated Reverse). AR never
/// calls CreateJournalEntryCommand/PostJournalEntryCommand itself anywhere - VoucherPostingService is the
/// only caller of those. Never mutates a balance itself; only ever returns a VoucherId reference. Mirrors
/// AccountsPayablePostingService exactly, with the ledger direction flipped (Receivable is Debited where
/// Payable is Credited, since Receivable is an Asset and Payable is a Liability).
/// </summary>
public sealed class AccountsReceivablePostingService(ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    public async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description,
        IReadOnlyList<VoucherLineRequest> lines, Guid actorId, CancellationToken cancellationToken)
    {
        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("AR_VOUCHER_NOT_FOUND", "The Voucher created for this Accounts Receivable posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }

    /// <summary>Debit receivableAccountId (increases the asset) / Credit each source Line (increases
    /// Revenue) - the shape a fresh Customer Invoice posting uses, and identically the shape a Debit Note
    /// posting uses (Business Rule 8: a Debit Note adds revenue/correction and increases what is owed, the
    /// same direction as the original Invoice).</summary>
    public static List<VoucherLineRequest> BuildDebitShapedLines(
        Guid receivableAccountId, decimal totalAmount, IEnumerable<(Guid AccountId, decimal Amount)> sourceLines) =>
        [new VoucherLineRequest(receivableAccountId, totalAmount, 0m, null, null),
            .. sourceLines.Select(l => new VoucherLineRequest(l.AccountId, 0m, l.Amount, null, null))];

    /// <summary>Credit receivableAccountId (reduces the asset) / Debit each source Line (reverses/reduces
    /// the original revenue) - the Credit Note posting shape (Business Rule 8), the structural mirror image
    /// of BuildDebitShapedLines.</summary>
    public static List<VoucherLineRequest> BuildCreditShapedLines(
        Guid receivableAccountId, decimal totalAmount, IEnumerable<(Guid AccountId, decimal Amount)> sourceLines) =>
        [.. sourceLines.Select(l => new VoucherLineRequest(l.AccountId, l.Amount, 0m, null, null)),
            new VoucherLineRequest(receivableAccountId, 0m, totalAmount, null, null)];
}
