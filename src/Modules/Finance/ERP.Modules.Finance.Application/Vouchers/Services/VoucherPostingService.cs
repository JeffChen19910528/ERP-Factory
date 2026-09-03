using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.SharedKernel.Domain;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;

namespace ERP.Modules.Finance.Application.Vouchers.Services;

/// <summary>
/// The only place a Voucher is ever Posted (docs/specifications/usecases/finance/Voucher.md, Business Rule
/// 5) - builds JournalEntryLineRequest[] directly from the Voucher's own Lines and posts through the exact
/// same CreateJournalEntryCommand/PostJournalEntryCommand a manual Journal Entry or an automatic Inventory
/// posting already use (mirrors AutomaticPostingResolver's own shape), with
/// SourceReferenceType = "Finance.Voucher" for traceability back to the originating document. This is the
/// architectural enforcement of "Voucher never updates balances directly" - Voucher.Post only ever stores a
/// Guid reference; every actual balance mutation happens inside PostJournalEntryCommandHandler's own
/// LedgerBalancePostingService call, untouched by this sprint.
/// </summary>
public sealed class VoucherPostingService(ISender sender, IVoucherRepository voucherRepository, IUnitOfWork unitOfWork)
{
    public async Task PostAsync(VoucherAggregate voucher, Guid actorId, CancellationToken cancellationToken)
    {
        var lines = voucher.Lines
            .Select(l => new JournalEntryLineRequest(l.AccountId, l.DebitAmount, l.CreditAmount, l.CurrencyId, l.Description))
            .ToList();

        var journalEntryId = await sender.Send(
            new CreateJournalEntryCommand(
                voucher.FiscalPeriodId, voucher.PostingDate, voucher.Description, "Finance.Voucher", voucher.Id, lines),
            cancellationToken);

        await sender.Send(new PostJournalEntryCommand(journalEntryId), cancellationToken);

        voucher.Post(journalEntryId, actorId);
        voucherRepository.Update(voucher);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
