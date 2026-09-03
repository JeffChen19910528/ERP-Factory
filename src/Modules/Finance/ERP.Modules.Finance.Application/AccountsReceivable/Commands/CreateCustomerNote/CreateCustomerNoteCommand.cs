using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceStatus;
using CustomerNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerNote;

public sealed record CreateCustomerNoteCommand(
    string NoteNumber, CustomerNoteType NoteType, Guid CustomerInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<CustomerNoteLineRequest> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerNote";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCustomerNoteCommandValidator : AbstractValidator<CreateCustomerNoteCommand>
{
    public CreateCustomerNoteCommandValidator()
    {
        RuleFor(x => x.NoteNumber).NotEmpty();
        RuleFor(x => x.CustomerInvoiceId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Lines).Must(l => l.Count >= 1).WithMessage("A Customer Note requires at least 1 Line.");
    }
}

/// <summary>A Note can only adjust an already-posted receivable - the referenced Invoice must be Approved
/// (docs/specifications/usecases/finance/AccountsReceivable.md, Edge Cases, AR_CUSTOMER_INVOICE_NOT_APPROVED).</summary>
public sealed class CreateCustomerNoteCommandHandler(
    ICustomerNoteRepository noteRepository, ICustomerInvoiceRepository invoiceRepository, IFiscalYearRepository fiscalYearRepository,
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreateCustomerNoteCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerNoteCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Customer Note.");

        var invoice = await invoiceRepository.GetByIdAsync(request.CustomerInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerInvoice", request.CustomerInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);

        if (invoice.Status != CustomerInvoiceStatus.Approved)
        {
            throw new BusinessRuleViolationException(
                "AR_CUSTOMER_INVOICE_NOT_APPROVED", "A Customer Note can only reference an Approved Customer Invoice.");
        }

        if (await noteRepository.ExistsWithNumberInCompanyAsync(companyId, request.NoteNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CUSTOMER_NOTE_NUMBER_ALREADY_EXISTS", $"Note Number '{request.NoteNumber}' already exists in this Company.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var lineInputs = await AccountsReceivableAccountValidation.ValidateAndBuildNoteLinesAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var note = CustomerNoteAggregate.Create(
            currentUser.TenantId, companyId, request.NoteNumber, request.NoteType, request.CustomerInvoiceId, request.FiscalPeriodId,
            request.PostingDate, request.Description, lineInputs, currentUser.UserId);

        noteRepository.Add(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return note.Id;
    }
}
