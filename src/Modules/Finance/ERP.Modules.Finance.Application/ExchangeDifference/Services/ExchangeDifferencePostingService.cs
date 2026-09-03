using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ExchangeDifferenceCalculationService = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceCalculationService;
using ExchangeDifferenceOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceOutcome;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Services;

/// <summary>
/// The only place a Revaluation Run ever creates a real accounting posting (docs/specifications/usecases/
/// finance/ExchangeDifferenceManagement.md, Business Rule 5) - mirrors DepreciationPostingService exactly:
/// builds VoucherLineRequest[], calls the pre-existing CreateVoucherCommand (VoucherType.Journal), then the
/// pre-existing VoucherPostingService.PostAsync directly. Exchange Difference never calls
/// CreateJournalEntryCommand/PostJournalEntryCommand itself anywhere, never writes to LedgerBalance. Only ever
/// returns a VoucherId reference.
/// </summary>
public sealed class ExchangeDifferencePostingService(
    ISender sender, IVoucherRepository voucherRepository, VoucherPostingService voucherPostingService)
{
    /// <summary>One consolidated Voucher line per distinct revalued Account (net of that Account's own
    /// difference), plus one aggregated Exchange Gain line and/or one aggregated Exchange Loss line - amounts
    /// summed per Account, never one line pair per result (Business Rule 13, Lifecycle - "Post" step 4).
    /// <paramref name="postings"/> supplies each surviving result's own AccountId, AccountGroup and signed
    /// ExchangeDifferenceAmount.</summary>
    public static IReadOnlyList<VoucherLineRequest> BuildConsolidatedLines(
        IEnumerable<(Guid AccountId, global::ERP.Modules.Finance.Domain.Accounts.AccountGroup AccountGroup, decimal ExchangeDifferenceAmount, Guid? CurrencyId)> postings,
        Guid exchangeGainAccountId,
        Guid exchangeLossAccountId)
    {
        var accountLines = postings
            .GroupBy(p => p.AccountId)
            .Select(g =>
            {
                var currencyId = g.First().CurrencyId;
                var accountGroup = g.First().AccountGroup;
                var netDifference = g.Sum(p => p.ExchangeDifferenceAmount);
                var direction = ExchangeDifferenceCalculationService.BuildPostingDirection(accountGroup, netDifference);
                return (Line: new VoucherLineRequest(g.Key, direction.AccountDebit, direction.AccountCredit, currencyId, "Exchange Revaluation"), direction);
            })
            .Where(x => x.direction.PostsAnything)
            .ToList();

        var totalGain = accountLines.Where(x => x.direction.Outcome == ExchangeDifferenceOutcome.Gain).Sum(x => x.direction.ContraCredit);
        var totalLoss = accountLines.Where(x => x.direction.Outcome == ExchangeDifferenceOutcome.Loss).Sum(x => x.direction.ContraDebit);

        var lines = accountLines.Select(x => x.Line).ToList();

        if (totalGain > 0m)
        {
            lines.Add(new VoucherLineRequest(exchangeGainAccountId, 0m, totalGain, null, "Exchange Gain"));
        }

        if (totalLoss > 0m)
        {
            lines.Add(new VoucherLineRequest(exchangeLossAccountId, totalLoss, 0m, null, "Exchange Loss"));
        }

        return lines;
    }

    public async Task<Guid> PostAsync(
        string voucherNumber, DateOnly postingDate, Guid fiscalPeriodId, string description, IReadOnlyList<VoucherLineRequest> lines,
        Guid actorId, CancellationToken cancellationToken)
    {
        var voucherId = await sender.Send(
            new CreateVoucherCommand(voucherNumber, VoucherType.Journal, fiscalPeriodId, postingDate, description, lines), cancellationToken);

        var voucher = await voucherRepository.GetByIdAsync(voucherId, cancellationToken)
            ?? throw new DomainException(
                "REVALUATION_VOUCHER_NOT_FOUND", "The Voucher created for this Revaluation posting could not be reloaded.");

        await voucherPostingService.PostAsync(voucher, actorId, cancellationToken);

        return voucherId;
    }
}
