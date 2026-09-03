using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Bank.Services;

/// <summary>
/// The only place a Bank Transaction ever creates a real accounting posting (docs/specifications/usecases/
/// finance/BankManagement.md, Business Rule 12) - "Bank Management never updates General Ledger directly"
/// literally: builds a 2-line VoucherLineRequest[], calls the pre-existing CreateVoucherCommand, then the
/// pre-existing VoucherPostingService.PostAsync directly - posting the Voucher immediately from Draft. A
/// sibling of CashPostingService, not shared code (Architecture Notes: CQRS shape) - never mutates a balance
/// itself; only ever returns a VoucherId reference. A Bank Transfer's two linked Bank Transactions
/// (TransferOut/TransferIn) share exactly one Voucher created by a single call to this method.
/// </summary>
public sealed class BankPostingService(ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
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
            ?? throw new DomainException("BANK_VOUCHER_NOT_FOUND", "The Voucher created for this Bank posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
