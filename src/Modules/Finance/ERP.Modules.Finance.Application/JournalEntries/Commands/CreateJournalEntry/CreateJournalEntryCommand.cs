using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using JournalEntryType = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType;

namespace ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;

/// <summary>Manual Finance Manager Create and Finance's own internal automatic-posting event handlers share
/// this exact command (Business Rule 13, docs/specifications/usecases/finance/GeneralLedger.md) - zero
/// duplicated posting logic. JournalType defaults to General when omitted (Journal.md Business Rule 3) - a
/// caller-supplied Reversal is rejected by the aggregate itself (JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED).</summary>
public sealed record CreateJournalEntryCommand(
    Guid FiscalPeriodId, DateOnly PostingDate, string Description, string? SourceReferenceType, Guid? SourceReferenceId,
    IReadOnlyList<JournalEntryLineRequest> Lines, JournalEntryType? JournalType = null) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "JournalEntry";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateJournalEntryCommandValidator : AbstractValidator<CreateJournalEntryCommand>
{
    public CreateJournalEntryCommandValidator()
    {
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Lines).Must(l => l.Count >= 2).WithMessage("A Journal Entry requires at least 2 Lines.");
    }
}

public sealed class CreateJournalEntryCommandHandler(
    IJournalEntryRepository journalEntryRepository, IFiscalYearRepository fiscalYearRepository, IAccountRepository accountRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreateJournalEntryCommand, Guid>
{
    public async Task<Guid> Handle(CreateJournalEntryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Journal Entry.");

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var lineInputs = await JournalEntryLineAccountValidation.ValidateAndBuildAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var entry = JournalEntryAggregate.Create(
            currentUser.TenantId, companyId, request.FiscalPeriodId, request.PostingDate, request.Description, request.SourceReferenceType,
            request.SourceReferenceId, lineInputs, currentUser.UserId, request.JournalType ?? JournalEntryType.General);

        journalEntryRepository.Add(entry);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.Id;
    }
}
