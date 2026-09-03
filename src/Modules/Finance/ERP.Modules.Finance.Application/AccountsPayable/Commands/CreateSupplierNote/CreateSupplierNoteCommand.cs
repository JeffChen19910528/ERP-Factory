using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using SupplierInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceStatus;
using SupplierNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierNote;

public sealed record CreateSupplierNoteCommand(
    string NoteNumber, SupplierNoteType NoteType, Guid SupplierInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<SupplierNoteLineRequest> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierNote";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSupplierNoteCommandValidator : AbstractValidator<CreateSupplierNoteCommand>
{
    public CreateSupplierNoteCommandValidator()
    {
        RuleFor(x => x.NoteNumber).NotEmpty();
        RuleFor(x => x.SupplierInvoiceId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Lines).Must(l => l.Count >= 1).WithMessage("A Supplier Note requires at least 1 Line.");
    }
}

/// <summary>A Note can only adjust an already-posted liability - the referenced Invoice must be Approved
/// (docs/specifications/usecases/finance/AccountsPayable.md, Edge Cases, AP_SUPPLIER_INVOICE_NOT_APPROVED).</summary>
public sealed class CreateSupplierNoteCommandHandler(
    ISupplierNoteRepository noteRepository, ISupplierInvoiceRepository invoiceRepository, IFiscalYearRepository fiscalYearRepository,
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreateSupplierNoteCommand, Guid>
{
    public async Task<Guid> Handle(CreateSupplierNoteCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Supplier Note.");

        var invoice = await invoiceRepository.GetByIdAsync(request.SupplierInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierInvoice", request.SupplierInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);

        if (invoice.Status != SupplierInvoiceStatus.Approved)
        {
            throw new BusinessRuleViolationException(
                "AP_SUPPLIER_INVOICE_NOT_APPROVED", "A Supplier Note can only reference an Approved Supplier Invoice.");
        }

        if (await noteRepository.ExistsWithNumberInCompanyAsync(companyId, request.NoteNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "SUPPLIER_NOTE_NUMBER_ALREADY_EXISTS", $"Note Number '{request.NoteNumber}' already exists in this Company.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var lineInputs = await AccountsPayableAccountValidation.ValidateAndBuildNoteLinesAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var note = SupplierNoteAggregate.Create(
            currentUser.TenantId, companyId, request.NoteNumber, request.NoteType, request.SupplierInvoiceId, request.FiscalPeriodId,
            request.PostingDate, request.Description, lineInputs, currentUser.UserId);

        noteRepository.Add(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return note.Id;
    }
}
