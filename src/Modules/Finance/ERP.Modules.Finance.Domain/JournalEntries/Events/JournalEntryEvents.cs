using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.JournalEntries.Events;

public sealed record JournalEntryCreated(Guid JournalEntryId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalDebit) : DomainEvent;

public sealed record JournalEntryPosted(Guid JournalEntryId, Guid FiscalPeriodId) : DomainEvent;

public sealed record JournalEntryReversed(Guid JournalEntryId, Guid ReversingJournalEntryId) : DomainEvent;
