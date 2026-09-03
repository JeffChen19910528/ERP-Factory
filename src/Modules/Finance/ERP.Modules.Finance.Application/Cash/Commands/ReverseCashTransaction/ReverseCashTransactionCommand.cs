using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.ReverseCashTransaction;

/// <summary>Creates and Posts a new reversing Cash Transaction, reversing the original's own Voucher through
/// the pre-existing ReverseVoucherCommand (never touching JournalEntry/LedgerBalance directly - Business
/// Rule 8) - never mutates or deletes the original (docs/specifications/usecases/finance/CashManagement.md,
/// Business Rule 6). A Cash Transfer's linked TransferOut/TransferIn pair share exactly one Voucher, so
/// reversing either side reverses both together in a single call - ReverseVoucherCommand is invoked only
/// once, and the same resulting reversal VoucherId Posts both reversal Cash Transactions.</summary>
public sealed record ReverseCashTransactionCommand(Guid Id, DateOnly ReversalTransactionDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashTransaction";
    public string Action => "Reverse";
    public string? EntityId => Id.ToString();
}

public sealed class ReverseCashTransactionCommandValidator : AbstractValidator<ReverseCashTransactionCommand>
{
    public ReverseCashTransactionCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class ReverseCashTransactionCommandHandler(
    ICashTransactionRepository cashTransactionRepository, IFiscalYearRepository fiscalYearRepository,
    ICashPeriodClosingRepository cashPeriodClosingRepository, ISender sender, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReverseCashTransactionCommand, Guid>
{
    public async Task<Guid> Handle(ReverseCashTransactionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var original = await cashTransactionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CashTransaction", request.Id);

        original.EnsureBelongsToCompany(companyId);
        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, original.FiscalPeriodId, cancellationToken);

        CashTransactionAggregate? pair = null;
        if (original.TransferGroupId.HasValue)
        {
            pair = await cashTransactionRepository.GetTransferPairAsync(original.TransferGroupId.Value, original.Id, cancellationToken);
        }

        // Business Rule 8 (docs/specifications/usecases/finance/FinancialClosing.md): a Reversal creates a new
        // dated Cash Transaction into the ORIGINAL's own FiscalPeriodId (CreateReversal reuses it unchanged) -
        // guarded here using that same FiscalPeriodId, for the original's own Cash Account and, if this was a
        // Transfer, the paired Cash Account too.
        if (await cashPeriodClosingRepository.ExistsAsync(companyId, original.CashAccountId, original.FiscalPeriodId, cancellationToken)
            || (pair is not null && await cashPeriodClosingRepository.ExistsAsync(companyId, pair.CashAccountId, pair.FiscalPeriodId, cancellationToken)))
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_ALREADY_CLOSED", "This Cash Account's own Fiscal Period has already been Closed by a CashPeriodClosing.");
        }

        var reversal = original.CreateReversal(original.FiscalPeriodId, request.ReversalTransactionDate, currentUser.UserId);
        cashTransactionRepository.Add(reversal);

        var reversalVoucherId = await sender.Send(
            new ReverseVoucherCommand(original.VoucherId!.Value, request.ReversalTransactionDate), cancellationToken);

        reversal.Post(reversalVoucherId, currentUser.UserId);
        original.MarkReversed(reversal.Id, currentUser.UserId);
        cashTransactionRepository.Update(original);

        if (pair is not null && pair.Status == CashTransactionStatus.Posted)
        {
            var pairReversal = pair.CreateReversal(pair.FiscalPeriodId, request.ReversalTransactionDate, currentUser.UserId);
            cashTransactionRepository.Add(pairReversal);
            pairReversal.Post(reversalVoucherId, currentUser.UserId);
            pair.MarkReversed(pairReversal.Id, currentUser.UserId);
            cashTransactionRepository.Update(pair);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reversal.Id;
    }
}
