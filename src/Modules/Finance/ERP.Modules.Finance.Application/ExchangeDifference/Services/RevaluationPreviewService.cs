using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;
using ExchangeDifferenceCalculationService = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceCalculationService;
using ExchangeDifferenceOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceOutcome;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationResultEntity = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResult;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;
using RevaluationScopeType = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationScopeType;
using SettlementSourceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.SettlementSourceType;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Services;

/// <summary>
/// The single, shared eligibility-and-calculation scan behind the read-only Preview query, the Draft-persisting
/// Create command, and the Foreign Currency Balance read model (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Lifecycle - "Preview a Run"). Persists nothing and mutates nothing: it only
/// reads Accounts, LedgerBalances, Cash/Bank transactions and Currency rates.
///
/// Never touches LedgerBalance except to READ it (Business Rule 5) - no LedgerBalance method other than the
/// repository's own read is ever reachable from this file.
///
/// Rates are memoized per (Currency, Date) for the lifetime of one scan, so N Accounts sharing one currency
/// cost exactly one HTTP round trip to the Currency module (Risk 12).
/// </summary>
public sealed class RevaluationPreviewService(
    IAccountRepository accountRepository,
    ILedgerBalanceRepository ledgerBalanceRepository,
    IFiscalYearRepository fiscalYearRepository,
    IRevaluationRunRepository revaluationRunRepository,
    IExchangeRateService exchangeRateService,
    ICashAccountRepository cashAccountRepository,
    ICashTransactionRepository cashTransactionRepository,
    IBankAccountRepository bankAccountRepository,
    IBankTransactionRepository bankTransactionRepository)
{
    public const string ReasonNoBalance = "NO_FOREIGN_CURRENCY_BALANCE";
    public const string ReasonRateUnavailable = "EXCHANGE_RATE_NOT_AVAILABLE";
    public const string ReasonZeroDifference = "EXCHANGE_DIFFERENCE_ZERO";
    public const string ReasonAlreadyRevalued = "ACCOUNT_ALREADY_REVALUED_FOR_PERIOD";
    public const string ReasonSettlementAlreadyRecognized = "SETTLEMENT_ALREADY_RECOGNIZED";
    public const string ReasonSettlementNotPosted = "SETTLEMENT_NOT_POSTED";
    public const string ReasonSettlementNotForeignCurrency = "SETTLEMENT_NOT_FOREIGN_CURRENCY";
    public const string ReasonSettlementNotFound = "SETTLEMENT_NOT_FOUND";
    public const string ReasonAccountNotPostable = "ACCOUNT_NOT_POSTING_ALLOWED";

    public async Task<RevaluationPreviewDto> PreviewAsync(
        Guid companyId,
        ExchangeDifferenceType differenceType,
        Guid fiscalPeriodId,
        DateOnly revaluationDate,
        RevaluationScopeType scopeType,
        Guid? scopeCurrencyId,
        IReadOnlyList<Guid> scopeAccountIds,
        IReadOnlyList<RevaluationSettlementRequest> settlements,
        CancellationToken cancellationToken)
    {
        var rateCache = new Dictionary<(Guid CurrencyId, DateOnly AsOf), decimal?>();
        var claimedKeys = (await revaluationRunRepository.GetClaimedIdempotencyKeysAsync(companyId, cancellationToken)).ToHashSet();

        var lines = differenceType == ExchangeDifferenceType.Realized
            ? await BuildRealizedLinesAsync(companyId, fiscalPeriodId, settlements, claimedKeys, rateCache, cancellationToken)
            : await BuildUnrealizedLinesAsync(
                companyId, fiscalPeriodId, revaluationDate, scopeType, scopeCurrencyId, scopeAccountIds, claimedKeys, rateCache, cancellationToken);

        return new RevaluationPreviewDto(
            differenceType.ToString(), fiscalPeriodId, revaluationDate, scopeType.ToString(), scopeCurrencyId, scopeAccountIds, lines);
    }

    /// <summary>Backs the read-only Foreign Currency Balance / Currency Exposure query. Reuses the identical
    /// unrealized scan the Preview uses so the two views can never disagree (Reporting Requirements).</summary>
    public async Task<ForeignCurrencyBalanceReportDto> GetForeignCurrencyBalancesAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly asOfDate, Guid? currencyId, CancellationToken cancellationToken)
    {
        var preview = await PreviewAsync(
            companyId, ExchangeDifferenceType.Unrealized, fiscalPeriodId, asOfDate,
            currencyId is null ? RevaluationScopeType.AllForeignCurrencyAccounts : RevaluationScopeType.Currency,
            currencyId, [], [], cancellationToken);

        // A balance the Preview skipped only because it is already revalued, or only because the difference
        // rounds to zero, is still a real exposure the treasury view must show - so every line is surfaced here,
        // with the skip reason carried through rather than filtering the row away.
        var balances = preview.Lines
            .Where(l => l.SkipReason != ReasonNoBalance)
            .Select(l => new ForeignCurrencyBalanceDto(
                l.AccountId, l.AccountCode, l.AccountName, l.AccountGroup, l.CurrencyId, l.FiscalPeriodId, l.ForeignCurrencyAmount,
                l.PreviousRate, l.RevaluationRate, l.CarryingFunctionalAmount, l.RevaluedFunctionalAmount, l.ExchangeDifferenceAmount,
                l.DifferenceOutcome, AlreadyRevaluedForPeriod: l.SkipReason == ReasonAlreadyRevalued,
                UnavailableReason: l.SkipReason == ReasonRateUnavailable ? ReasonRateUnavailable : null))
            .ToList();

        var exposure = balances
            .GroupBy(b => b.CurrencyId)
            .Select(g => new CurrencyExposureDto(
                g.Key,
                g.Count(),
                g.Sum(b => b.ForeignCurrencyAmount),
                g.Sum(b => b.CarryingFunctionalAmount),
                g.Sum(b => b.RevaluedFunctionalAmount),
                g.Sum(b => b.UnrealizedExchangeDifference)))
            .OrderBy(g => g.CurrencyId)
            .ToList();

        return new ForeignCurrencyBalanceReportDto(fiscalPeriodId, asOfDate, balances, exposure);
    }

    /// <summary>Every Company Account that is denominated in a foreign currency and can actually be posted to -
    /// the definition of "in scope for unrealized revaluation" (Preconditions; ChartOfAccounts.md Business Rule
    /// 8: a set CurrencyId means the Account is denominated in that foreign currency).</summary>
    public async Task<IReadOnlyList<AccountAggregate>> GetForeignCurrencyAccountsAsync(
        Guid companyId, Guid? currencyId, IReadOnlyList<Guid>? explicitAccountIds, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        var candidates = accounts.Where(a => a.CurrencyId is not null && a.Status == AccountStatus.Active && a.IsPostingAllowed);

        if (currencyId is not null)
        {
            candidates = candidates.Where(a => a.CurrencyId == currencyId.Value);
        }

        if (explicitAccountIds is { Count: > 0 })
        {
            var wanted = explicitAccountIds.ToHashSet();
            candidates = candidates.Where(a => wanted.Contains(a.Id));
        }

        return candidates.OrderBy(a => a.AccountCode, StringComparer.Ordinal).ToList();
    }

    private async Task<List<RevaluationPreviewLineDto>> BuildUnrealizedLinesAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly revaluationDate, RevaluationScopeType scopeType, Guid? scopeCurrencyId,
        IReadOnlyList<Guid> scopeAccountIds, HashSet<string> claimedKeys, Dictionary<(Guid, DateOnly), decimal?> rateCache,
        CancellationToken cancellationToken)
    {
        var effectiveCurrencyId = scopeType == RevaluationScopeType.Currency ? scopeCurrencyId : null;
        var effectiveAccountIds = scopeType == RevaluationScopeType.ExplicitAccounts ? scopeAccountIds : null;

        var accounts = await GetForeignCurrencyAccountsAsync(companyId, effectiveCurrencyId, effectiveAccountIds, cancellationToken);

        var balances = (await ledgerBalanceRepository.GetByFiscalPeriodAsync(companyId, fiscalPeriodId, null, cancellationToken))
            .ToDictionary(b => b.AccountId, b => b.ClosingBalance);

        var periodStartDate = await ResolvePeriodStartDateAsync(companyId, fiscalPeriodId, cancellationToken);

        var lines = new List<RevaluationPreviewLineDto>(accounts.Count);

        foreach (var account in accounts)
        {
            var currencyId = account.CurrencyId!.Value;

            if (claimedKeys.Contains(RevaluationResultEntity.BuildIdempotencyKey(account.Id, fiscalPeriodId)))
            {
                lines.Add(SkippedAccountLine(account, currencyId, fiscalPeriodId, ReasonAlreadyRevalued));
                continue;
            }

            var foreignCurrencyAmount = balances.TryGetValue(account.Id, out var closing) ? closing : 0m;
            if (foreignCurrencyAmount == 0m)
            {
                lines.Add(SkippedAccountLine(account, currencyId, fiscalPeriodId, ReasonNoBalance));
                continue;
            }

            var revaluationRate = await ResolveRateAsync(rateCache, currencyId, revaluationDate, cancellationToken);
            if (revaluationRate is null)
            {
                lines.Add(SkippedAccountLine(account, currencyId, fiscalPeriodId, ReasonRateUnavailable, foreignCurrencyAmount));
                continue;
            }

            // The carrying rate: what this Account was last actually carried at. See the spec's own "The
            // Functional-Currency Model This Platform Actually Has" - this platform has no per-posting
            // historical rate, so the baseline is the last Posted revaluation's own rate, else the Fiscal
            // Period's opening rate. Never a fabricated 1.0.
            var previousRate = await revaluationRunRepository.GetLastPostedRevaluationRateAsync(
                    companyId, account.Id, currencyId, cancellationToken)
                ?? await ResolveRateAsync(rateCache, currencyId, periodStartDate, cancellationToken);

            if (previousRate is null)
            {
                lines.Add(SkippedAccountLine(account, currencyId, fiscalPeriodId, ReasonRateUnavailable, foreignCurrencyAmount));
                continue;
            }

            lines.Add(BuildComputedLine(
                account, currencyId, fiscalPeriodId, foreignCurrencyAmount, previousRate.Value, revaluationRate.Value,
                settlementSourceType: null, settlementReferenceId: null));
        }

        return lines;
    }

    private async Task<List<RevaluationPreviewLineDto>> BuildRealizedLinesAsync(
        Guid companyId, Guid fiscalPeriodId, IReadOnlyList<RevaluationSettlementRequest> settlements, HashSet<string> claimedKeys,
        Dictionary<(Guid, DateOnly), decimal?> rateCache, CancellationToken cancellationToken)
    {
        var lines = new List<RevaluationPreviewLineDto>(settlements.Count);

        foreach (var settlement in settlements)
        {
            if (!Enum.TryParse<SettlementSourceType>(settlement.SettlementSourceType, ignoreCase: true, out var sourceType))
            {
                throw new BusinessRuleViolationException(
                    "REVALUATION_SETTLEMENT_SOURCE_INVALID", $"'{settlement.SettlementSourceType}' is not a supported Settlement Source Type.");
            }

            var resolved = sourceType == SettlementSourceType.CashTransaction
                ? await ResolveCashSettlementAsync(companyId, settlement.SettlementReferenceId, cancellationToken)
                : await ResolveBankSettlementAsync(companyId, settlement.SettlementReferenceId, cancellationToken);

            if (resolved.FailureReason is not null)
            {
                lines.Add(SkippedSettlementLine(settlement, sourceType, fiscalPeriodId, resolved.FailureReason));
                continue;
            }

            if (claimedKeys.Contains(RevaluationResultEntity.BuildIdempotencyKey(sourceType, settlement.SettlementReferenceId)))
            {
                lines.Add(SkippedSettlementLine(settlement, sourceType, fiscalPeriodId, ReasonSettlementAlreadyRecognized));
                continue;
            }

            var glAccount = await accountRepository.GetByIdAsync(resolved.LinkedGlAccountId!.Value, cancellationToken);
            if (glAccount is null || glAccount.CompanyId != companyId || glAccount.Status != AccountStatus.Active || !glAccount.IsPostingAllowed)
            {
                lines.Add(SkippedSettlementLine(settlement, sourceType, fiscalPeriodId, ReasonAccountNotPostable));
                continue;
            }

            var currencyId = resolved.CurrencyId!.Value;

            // The booking rate (what the settled item was originally recorded at) vs the settlement rate (the
            // rate on the day the money actually moved). The difference between them is realized: locked in,
            // never reversing.
            var bookingRate = await ResolveRateAsync(rateCache, currencyId, settlement.BookingRateDate, cancellationToken);
            var settlementRate = await ResolveRateAsync(rateCache, currencyId, resolved.SettlementDate!.Value, cancellationToken);

            if (bookingRate is null || settlementRate is null)
            {
                lines.Add(SkippedSettlementLine(settlement, sourceType, fiscalPeriodId, ReasonRateUnavailable));
                continue;
            }

            lines.Add(BuildComputedLine(
                glAccount, currencyId, fiscalPeriodId, resolved.SignedAmount, bookingRate.Value, settlementRate.Value,
                sourceType, settlement.SettlementReferenceId));
        }

        return lines;
    }

    private sealed record ResolvedSettlement(
        Guid? LinkedGlAccountId, Guid? CurrencyId, decimal SignedAmount, DateOnly? SettlementDate, string? FailureReason);

    private async Task<ResolvedSettlement> ResolveCashSettlementAsync(Guid companyId, Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await cashTransactionRepository.GetByIdAsync(transactionId, cancellationToken);
        if (transaction is null || transaction.CompanyId != companyId)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotFound);
        }

        if (transaction.Status != CashTransactionStatus.Posted)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotPosted);
        }

        var cashAccount = await cashAccountRepository.GetByIdAsync(transaction.CashAccountId, cancellationToken);
        if (cashAccount is null || cashAccount.CompanyId != companyId)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotFound);
        }

        if (cashAccount.CurrencyId is null)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotForeignCurrency);
        }

        return new ResolvedSettlement(
            cashAccount.LinkedGlAccountId, cashAccount.CurrencyId, transaction.SignedAmount, transaction.TransactionDate, null);
    }

    private async Task<ResolvedSettlement> ResolveBankSettlementAsync(Guid companyId, Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await bankTransactionRepository.GetByIdAsync(transactionId, cancellationToken);
        if (transaction is null || transaction.CompanyId != companyId)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotFound);
        }

        if (transaction.Status != BankTransactionStatus.Posted)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotPosted);
        }

        var bankAccount = await bankAccountRepository.GetByIdAsync(transaction.BankAccountId, cancellationToken);
        if (bankAccount is null || bankAccount.CompanyId != companyId)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotFound);
        }

        if (bankAccount.CurrencyId is null)
        {
            return new ResolvedSettlement(null, null, 0m, null, ReasonSettlementNotForeignCurrency);
        }

        return new ResolvedSettlement(
            bankAccount.LinkedGlAccountId, bankAccount.CurrencyId, transaction.SignedAmount, transaction.TransactionDate, null);
    }

    private static RevaluationPreviewLineDto BuildComputedLine(
        AccountAggregate account, Guid currencyId, Guid fiscalPeriodId, decimal foreignCurrencyAmount, decimal previousRate,
        decimal revaluationRate, SettlementSourceType? settlementSourceType, Guid? settlementReferenceId)
    {
        var carrying = ExchangeDifferenceCalculationService.ConvertToFunctional(foreignCurrencyAmount, previousRate);
        var revalued = ExchangeDifferenceCalculationService.ConvertToFunctional(foreignCurrencyAmount, revaluationRate);
        var difference = revalued - carrying;
        var differenceOutcome = ExchangeDifferenceCalculationService.ClassifyOutcome(account.AccountGroup, difference);

        var outcome = differenceOutcome == ExchangeDifferenceOutcome.None
            ? RevaluationResultOutcome.Skipped
            : RevaluationResultOutcome.Eligible;

        return new RevaluationPreviewLineDto(
            account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), currencyId, fiscalPeriodId,
            foreignCurrencyAmount, previousRate, revaluationRate, carrying, revalued, difference, differenceOutcome.ToString(),
            outcome.ToString(), outcome == RevaluationResultOutcome.Skipped ? ReasonZeroDifference : null, null,
            settlementSourceType?.ToString(), settlementReferenceId);
    }

    private static RevaluationPreviewLineDto SkippedAccountLine(
        AccountAggregate account, Guid currencyId, Guid fiscalPeriodId, string skipReason, decimal foreignCurrencyAmount = 0m) => new(
        account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), currencyId, fiscalPeriodId,
        foreignCurrencyAmount, 0m, 0m, 0m, 0m, 0m, ExchangeDifferenceOutcome.None.ToString(), RevaluationResultOutcome.Skipped.ToString(),
        skipReason, null, null, null);

    private static RevaluationPreviewLineDto SkippedSettlementLine(
        RevaluationSettlementRequest settlement, SettlementSourceType sourceType, Guid fiscalPeriodId, string skipReason) => new(
        Guid.Empty, string.Empty, string.Empty, global::ERP.Modules.Finance.Domain.Accounts.AccountGroup.Asset.ToString(), Guid.Empty,
        fiscalPeriodId, 0m, 0m, 0m, 0m, 0m, 0m, ExchangeDifferenceOutcome.None.ToString(), RevaluationResultOutcome.Skipped.ToString(),
        skipReason, null, sourceType.ToString(), settlement.SettlementReferenceId);

    private async Task<decimal?> ResolveRateAsync(
        Dictionary<(Guid, DateOnly), decimal?> cache, Guid currencyId, DateOnly asOfDate, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue((currencyId, asOfDate), out var cached))
        {
            return cached;
        }

        var rate = await exchangeRateService.GetRateAsOfAsync(currencyId, asOfDate, cancellationToken);

        // Business Rule 8: a non-positive rate crossing a module boundary is treated as no rate at all rather
        // than posted as-is - it would otherwise silently zero out or invert every converted amount.
        if (rate is <= 0m)
        {
            rate = null;
        }

        cache[(currencyId, asOfDate)] = rate;
        return rate;
    }

    private async Task<DateOnly> ResolvePeriodStartDateAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, fiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

        var period = fiscalYear.Periods.FirstOrDefault(p => p.Id == fiscalPeriodId)
            ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

        return period.StartDate;
    }
}
