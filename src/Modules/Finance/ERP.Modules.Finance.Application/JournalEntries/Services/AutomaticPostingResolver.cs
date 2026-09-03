using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;

namespace ERP.Modules.Finance.Application.JournalEntries.Services;

/// <summary>
/// Shared by every InventoryXxxHandler (Business Rule 11, docs/specifications/usecases/finance/
/// GeneralLedger.md) - resolves the current Open FiscalPeriod for the event's own Company/date and an Active
/// PostingRule for (EventType, Direction); if both resolve plus a usable, positive amount exists, posts a
/// balanced two-line Journal Entry through the exact same CreateJournalEntryCommand/PostJournalEntryCommand a
/// manual UI action would use. No rule/period/amount, or any exception the posting pipeline itself raises
/// (e.g. an Account failing ACCOUNT_NOT_POSTING_ALLOWED), is silently skipped and logged - never propagated
/// back to Inventory, which must never know or care whether Finance is even installed.
/// </summary>
public sealed class AutomaticPostingResolver(
    ISender sender, IFiscalYearRepository fiscalYearRepository, IPostingRuleRepository postingRuleRepository,
    ILogger<AutomaticPostingResolver> logger)
{
    public async Task TryPostAsync(
        Guid companyId, string eventType, string? direction, decimal? amount, DateOnly postingDate, string description,
        string sourceReferenceType, Guid sourceReferenceId, CancellationToken cancellationToken)
    {
        if (amount is null || amount.Value <= 0)
        {
            logger.LogInformation(
                "Skipped automatic posting for {EventType}/{ReferenceType}:{ReferenceId} - no usable monetary amount on the event.",
                eventType, sourceReferenceType, sourceReferenceId);
            return;
        }

        try
        {
            var fiscalYear = await fiscalYearRepository.GetByPeriodDateAsync(companyId, postingDate, cancellationToken);
            var period = fiscalYear?.Periods.FirstOrDefault(p => p.StartDate <= postingDate && postingDate <= p.EndDate && p.Status == FiscalPeriodStatus.Open);

            if (period is null)
            {
                logger.LogInformation(
                    "Skipped automatic posting for {EventType}/{ReferenceType}:{ReferenceId} - no Open Fiscal Period covers {PostingDate} for Company {CompanyId}.",
                    eventType, sourceReferenceType, sourceReferenceId, postingDate, companyId);
                return;
            }

            var rule = await postingRuleRepository.GetActiveByEventAsync(companyId, eventType, direction, cancellationToken);
            if (rule is null)
            {
                logger.LogInformation(
                    "Skipped automatic posting for {EventType}/Direction {Direction} - no Active Posting Rule configured for Company {CompanyId}.",
                    eventType, direction, companyId);
                return;
            }

            var lines = new List<JournalEntryLineRequest>
            {
                new(rule.DebitAccountId, amount.Value, 0m, null, null),
                new(rule.CreditAccountId, 0m, amount.Value, null, null)
            };

            var journalEntryId = await sender.Send(
                new CreateJournalEntryCommand(period.Id, postingDate, description, sourceReferenceType, sourceReferenceId, lines),
                cancellationToken);

            await sender.Send(new PostJournalEntryCommand(journalEntryId), cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex, "Automatic posting for {EventType}/{ReferenceType}:{ReferenceId} failed and was skipped - Inventory is unaffected.",
                eventType, sourceReferenceType, sourceReferenceId);
        }
    }
}
