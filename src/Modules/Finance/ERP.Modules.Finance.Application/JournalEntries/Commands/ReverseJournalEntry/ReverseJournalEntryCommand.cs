using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;

namespace ERP.Modules.Finance.Application.JournalEntries.Commands.ReverseJournalEntry;

/// <summary>Creates and posts a new JournalEntry with every Line's Debit/Credit swapped,
/// SourceReferenceType = "Finance.JournalEntry" pointing back at the original, then marks the original
/// Reversed - never mutates or deletes the original entry (Business Rule 6, docs/specifications/usecases/
/// finance/GeneralLedger.md).</summary>
public sealed record ReverseJournalEntryCommand(Guid Id, DateOnly ReversalPostingDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "JournalEntry";
    public string Action => "Reverse";
    public string? EntityId => Id.ToString();
}

public sealed class ReverseJournalEntryCommandValidator : AbstractValidator<ReverseJournalEntryCommand>
{
    public ReverseJournalEntryCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class ReverseJournalEntryCommandHandler(
    IJournalEntryRepository journalEntryRepository, IFiscalYearRepository fiscalYearRepository,
    LedgerBalancePostingService ledgerBalancePostingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReverseJournalEntryCommand, Guid>
{
    public async Task<Guid> Handle(ReverseJournalEntryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var original = await journalEntryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("JournalEntry", request.Id);

        original.EnsureBelongsToCompany(companyId);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, original.FiscalPeriodId, cancellationToken);

        var reversal = original.CreateReversal(original.FiscalPeriodId, request.ReversalPostingDate, currentUser.UserId);
        journalEntryRepository.Add(reversal);

        reversal.Post(currentUser.UserId);
        await ledgerBalancePostingService.ApplyPostedEntryAsync(reversal, currentUser.TenantId, companyId, currentUser.UserId, cancellationToken);

        original.MarkReversed(reversal.Id, currentUser.UserId);
        journalEntryRepository.Update(original);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reversal.Id;
    }
}
