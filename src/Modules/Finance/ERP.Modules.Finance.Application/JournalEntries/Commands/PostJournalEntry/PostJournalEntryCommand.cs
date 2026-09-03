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

namespace ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;

/// <summary>Transitions Draft -> Posted and, in the same handler/transaction, updates one LedgerBalance row
/// per distinct AccountId touched by the entry's own Lines (Business Rule 6, docs/specifications/usecases/
/// finance/GeneralLedger.md) - the only place LedgerBalance is ever mutated. Re-checks FiscalPeriod.Status ==
/// Open at Post time, not just Create time, in case the period closed in between.</summary>
public sealed record PostJournalEntryCommand(Guid Id) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "JournalEntry";
    public string Action => "Post";
    public string? EntityId => Id.ToString();
}

public sealed class PostJournalEntryCommandValidator : AbstractValidator<PostJournalEntryCommand>
{
    public PostJournalEntryCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class PostJournalEntryCommandHandler(
    IJournalEntryRepository journalEntryRepository, IFiscalYearRepository fiscalYearRepository,
    LedgerBalancePostingService ledgerBalancePostingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<PostJournalEntryCommand>
{
    public async Task Handle(PostJournalEntryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var entry = await journalEntryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("JournalEntry", request.Id);

        entry.EnsureBelongsToCompany(companyId);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, entry.FiscalPeriodId, cancellationToken);

        entry.Post(currentUser.UserId);

        await ledgerBalancePostingService.ApplyPostedEntryAsync(entry, currentUser.TenantId, companyId, currentUser.UserId, cancellationToken);

        journalEntryRepository.Update(entry);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
