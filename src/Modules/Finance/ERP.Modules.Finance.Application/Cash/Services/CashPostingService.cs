using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Cash.Services;

/// <summary>
/// The only place a Cash Transaction ever creates a real accounting posting (docs/specifications/usecases/
/// finance/CashManagement.md, Business Rule 8) - "Cash never updates General Ledger directly, Journal
/// Posting remains inside Finance" literally: builds a 2-line VoucherLineRequest[], calls the pre-existing
/// CreateVoucherCommand, then the pre-existing VoucherPostingService.PostAsync directly - posting the
/// Voucher immediately from Draft, mirroring AccountsPayablePostingService/AccountsReceivablePostingService
/// exactly. Never mutates a balance itself; only ever returns a VoucherId reference. A Cash Transfer's two
/// linked Cash Transactions (TransferOut/TransferIn) share exactly one Voucher created by a single call to
/// this method - the caller Posts both Cash Transactions with the same returned VoucherId.
/// </summary>
public sealed class CashPostingService(ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    public async Task<Guid> PostTwoLineVoucherAsync(
        string voucherNumber, VoucherType voucherType, Guid fiscalPeriodId, DateOnly postingDate, string description,
        Guid debitAccountId, Guid creditAccountId, decimal amount, Guid actorId, CancellationToken cancellationToken)
    {
        var lines = new List<VoucherLineRequest>
        {
            new(debitAccountId, amount, 0m, null, null),
            new(creditAccountId, 0m, amount, null, null)
        };

        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, voucherType, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException("CASH_VOUCHER_NOT_FOUND", "The Voucher created for this Cash posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
