using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Commands.PrepareFiscalYearClosing;

/// <summary>Year Closing Preparation is a readiness gate only, never the closing itself (Business Rule 9,
/// docs/specifications/usecases/finance/GeneralLedger.md).</summary>
public sealed record PrepareFiscalYearClosingCommand(Guid FiscalYearId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FiscalYear";
    public string Action => "PrepareClosing";
    public string? EntityId => FiscalYearId.ToString();
}

public sealed class PrepareFiscalYearClosingCommandValidator : AbstractValidator<PrepareFiscalYearClosingCommand>
{
    public PrepareFiscalYearClosingCommandValidator() => RuleFor(x => x.FiscalYearId).NotEmpty();
}

public sealed class PrepareFiscalYearClosingCommandHandler(
    IFiscalYearRepository fiscalYearRepository, IJournalEntryRepository journalEntryRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<PrepareFiscalYearClosingCommand>
{
    public async Task Handle(PrepareFiscalYearClosingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);

        var periodIds = fiscalYear.Periods.Select(p => p.Id).ToList();
        var hasDraftEntries = await journalEntryRepository.HasDraftEntryForPeriodsAsync(companyId, periodIds, cancellationToken);

        fiscalYear.PrepareClosing(hasDraftEntries, currentUser.UserId);

        fiscalYearRepository.Update(fiscalYear);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
