using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.AccountsPayable.Services;

/// <summary>
/// The only place a Supplier Invoice/Note ever creates a real accounting posting (docs/specifications/
/// usecases/finance/AccountsPayable.md, Business Rule 5/8) - "AP creates accounting vouchers through
/// Finance's own existing services" literally: builds VoucherLineRequest[], calls the pre-existing
/// CreateVoucherCommand (VoucherType.Journal), then the pre-existing VoucherPostingService.PostAsync
/// directly - posting the Voucher immediately from Draft, skipping Voucher's own Submit/Workflow-approval
/// step entirely, since the Supplier Invoice's/Note's own approval is what authorized this (the same Draft-
/// predecessor path Voucher.Post already supports for its own system-generated Reverse). AP never calls
/// CreateJournalEntryCommand/PostJournalEntryCommand itself anywhere - VoucherPostingService is the only
/// caller of those. Never mutates a balance itself; only ever returns a VoucherId reference.
/// </summary>
public sealed class AccountsPayablePostingService(ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    public async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description,
        IReadOnlyList<VoucherLineRequest> lines, Guid actorId, CancellationToken cancellationToken)
    {
        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("AP_VOUCHER_NOT_FOUND", "The Voucher created for this Accounts Payable posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }

    /// <summary>Debit each source Line / Credit payableAccountId (increases the liability) - the shape a
    /// fresh Supplier Invoice posting uses, and identically the shape a Debit Note posting uses (Business
    /// Rule 8: a Debit Note adds expense/correction and increases what is owed, the same direction as the
    /// original Invoice).</summary>
    public static List<VoucherLineRequest> BuildDebitShapedLines(
        IEnumerable<(Guid AccountId, decimal Amount)> sourceLines, Guid payableAccountId, decimal totalAmount) =>
        [.. sourceLines.Select(l => new VoucherLineRequest(l.AccountId, l.Amount, 0m, null, null)),
            new VoucherLineRequest(payableAccountId, 0m, totalAmount, null, null)];

    /// <summary>Debit payableAccountId (reduces the liability) / Credit each source Line (reverses/reduces
    /// the original expense) - the Credit Note posting shape (Business Rule 8), the structural mirror image
    /// of BuildDebitShapedLines.</summary>
    public static List<VoucherLineRequest> BuildCreditShapedLines(
        IEnumerable<(Guid AccountId, decimal Amount)> sourceLines, Guid payableAccountId, decimal totalAmount) =>
        [new VoucherLineRequest(payableAccountId, totalAmount, 0m, null, null),
            .. sourceLines.Select(l => new VoucherLineRequest(l.AccountId, 0m, l.Amount, null, null))];
}
