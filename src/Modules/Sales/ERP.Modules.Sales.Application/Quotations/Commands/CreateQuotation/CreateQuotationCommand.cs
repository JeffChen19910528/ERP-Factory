using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Quotations.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using QuotationAggregate = global::ERP.Modules.Sales.Domain.Quotations.Quotation;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;

namespace ERP.Modules.Sales.Application.Quotations.Commands.CreateQuotation;

public sealed record CreateQuotationCommand(
    string Code,
    Guid CustomerId,
    Guid WarehouseId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly QuotationDate,
    DateOnly ExpiryDate,
    Guid? SalespersonId,
    Guid? DepartmentId,
    string? Remark,
    IReadOnlyCollection<QuotationLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Quotation";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateQuotationCommandValidator : AbstractValidator<CreateQuotationCommand>
{
    public CreateQuotationCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.ExpiryDate).GreaterThanOrEqualTo(x => x.QuotationDate);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountPercentage).InclusiveBetween(0, 100);
        });
    }
}

public sealed class CreateQuotationCommandHandler(
    QuotationRepository quotationRepository,
    ICustomerValidationService customerValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateQuotationCommand, Guid>
{
    public async Task<Guid> Handle(CreateQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Quotation.");

        if (await quotationRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("QUOTATION_CODE_TAKEN", $"Quotation code '{request.Code}' already exists in this company.");
        }

        var customer = await customerValidationService.GetAsync(request.CustomerId, cancellationToken);
        if (!customer.Exists)
        {
            throw new DomainException("CUSTOMER_NOT_FOUND", "The referenced Customer does not exist.");
        }

        if (!customer.IsActive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOT_ACTIVE", "Customer must be Active to create a Quotation.");
        }

        var quotation = QuotationAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.CustomerId, request.WarehouseId, request.CurrencyId,
            request.ExchangeRate, request.QuotationDate, request.ExpiryDate, request.SalespersonId, request.DepartmentId,
            request.Remark, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            quotation.AddLine(line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPercentage, line.TaxProfileId, line.Remark, currentUser.UserId);
        }

        quotationRepository.Add(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return quotation.Id;
    }
}
