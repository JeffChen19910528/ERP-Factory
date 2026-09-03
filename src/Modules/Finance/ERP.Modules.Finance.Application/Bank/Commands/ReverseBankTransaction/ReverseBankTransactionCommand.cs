using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.ReverseBankTransaction;

/// <summary>Creates and Posts a new reversing Bank Transaction, reversing the original's own Voucher through
/// the pre-existing ReverseVoucherCommand (never touching JournalEntry/LedgerBalance directly - Business
/// Rule 12) - never mutates or deletes the original (docs/specifications/usecases/finance/BankManagement.md,
/// Business Rule 6). A Bank Transfer's linked TransferOut/TransferIn pair share exactly one Voucher, so
/// reversing either side reverses both together in a single call.</summary>
public sealed record ReverseBankTransactionCommand(Guid Id, DateOnly ReversalTransactionDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankTransaction";
    public string Action => "Reverse";
    public string? EntityId => Id.ToString();
}

public sealed class ReverseBankTransactionCommandValidator : AbstractValidator<ReverseBankTransactionCommand>
{
    public ReverseBankTransactionCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class ReverseBankTransactionCommandHandler(
    IBankTransactionRepository bankTransactionRepository, IFiscalYearRepository fiscalYearRepository,
    IBankPeriodClosingRepository bankPeriodClosingRepository, ISender sender, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReverseBankTransactionCommand, Guid>
{
    public async Task<Guid> Handle(ReverseBankTransactionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var original = await bankTransactionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BankTransaction", request.Id);

        original.EnsureBelongsToCompany(companyId);
        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, original.FiscalPeriodId, cancellationToken);

        BankTransactionAggregate? pair = null;
        if (original.TransferGroupId.HasValue)
        {
            pair = await bankTransactionRepository.GetTransferPairAsync(original.TransferGroupId.Value, original.Id, cancellationToken);
        }

        // Business Rule 8 (docs/specifications/usecases/finance/FinancialClosing.md): a Reversal creates a new
        // dated Bank Transaction into the ORIGINAL's own FiscalPeriodId (CreateReversal reuses it unchanged) -
        // guarded here using that same FiscalPeriodId, for the original's own Bank Account and, if this was a
        // Transfer, the paired Bank Account too.
        if (await bankPeriodClosingRepository.ExistsAsync(companyId, original.BankAccountId, original.FiscalPeriodId, cancellationToken)
            || (pair is not null && await bankPeriodClosingRepository.ExistsAsync(companyId, pair.BankAccountId, pair.FiscalPeriodId, cancellationToken)))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_ALREADY_CLOSED", "This Bank Account's own Fiscal Period has already been Closed by a BankPeriodClosing.");
        }

        var reversal = original.CreateReversal(original.FiscalPeriodId, request.ReversalTransactionDate, currentUser.UserId);
        bankTransactionRepository.Add(reversal);

        var reversalVoucherId = await sender.Send(
            new ReverseVoucherCommand(original.VoucherId!.Value, request.ReversalTransactionDate), cancellationToken);

        reversal.Post(reversalVoucherId, currentUser.UserId);
        original.MarkReversed(reversal.Id, currentUser.UserId);
        bankTransactionRepository.Update(original);

        if (pair is not null && pair.Status == BankTransactionStatus.Posted)
        {
            var pairReversal = pair.CreateReversal(pair.FiscalPeriodId, request.ReversalTransactionDate, currentUser.UserId);
            bankTransactionRepository.Add(pairReversal);
            pairReversal.Post(reversalVoucherId, currentUser.UserId);
            pair.MarkReversed(pairReversal.Id, currentUser.UserId);
            bankTransactionRepository.Update(pair);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reversal.Id;
    }
}
