using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using JournalEntryType = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateJournalEntryRequest(
    Guid FiscalPeriodId, DateOnly PostingDate, string Description, string? SourceReferenceType, Guid? SourceReferenceId,
    IReadOnlyList<JournalEntryLineRequest> Lines, JournalEntryType? JournalType = null);

public sealed record ReverseJournalEntryRequest(DateOnly ReversalPostingDate);
