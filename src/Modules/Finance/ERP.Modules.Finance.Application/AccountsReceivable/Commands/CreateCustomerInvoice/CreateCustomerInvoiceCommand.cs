using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerInvoice;

public sealed record CreateCustomerInvoiceCommand(
    string InvoiceNumber, Guid CustomerId, Guid? InvoiceRequestId, Guid ReceivableAccountId, Guid FiscalPeriodId, DateOnly InvoiceDate,
    DateOnly DueDate, string Description, IReadOnlyList<CustomerInvoiceLineRequest> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerInvoice";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCustomerInvoiceCommandValidator : AbstractValidator<CreateCustomerInvoiceCommand>
{
    public CreateCustomerInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceNumber).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ReceivableAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.DueDate).GreaterThanOrEqualTo(x => x.InvoiceDate);
        RuleFor(x => x.Lines).Must(l => l.Count >= 1).WithMessage("A Customer Invoice requires at least 1 Line.");
    }
}

public sealed class CreateCustomerInvoiceCommandHandler(
    ICustomerInvoiceRepository invoiceRepository, IFiscalYearRepository fiscalYearRepository, IAccountRepository accountRepository,
    ICustomerValidationService customerValidationService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateCustomerInvoiceCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Customer Invoice.");

        if (await invoiceRepository.ExistsWithNumberInCompanyAsync(companyId, request.InvoiceNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CUSTOMER_INVOICE_NUMBER_ALREADY_EXISTS", $"Invoice Number '{request.InvoiceNumber}' already exists in this Company.");
        }

        var customer = await customerValidationService.GetAsync(request.CustomerId, cancellationToken);
        if (!customer.Exists)
        {
            throw new DomainException("CUSTOMER_NOT_FOUND", "The referenced Customer does not exist.");
        }

        if (!customer.IsActive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOT_ACTIVE", "Customer must be Active.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        await AccountsReceivableAccountValidation.ValidateAccountAsync(accountRepository, companyId, request.ReceivableAccountId, cancellationToken);

        var lineInputs = await AccountsReceivableAccountValidation.ValidateAndBuildInvoiceLinesAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var invoice = CustomerInvoiceAggregate.Create(
            currentUser.TenantId, companyId, request.InvoiceNumber, request.CustomerId, request.InvoiceRequestId, request.ReceivableAccountId,
            request.FiscalPeriodId, request.InvoiceDate, request.DueDate, request.Description, lineInputs, currentUser.UserId);

        invoiceRepository.Add(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return invoice.Id;
    }
}
