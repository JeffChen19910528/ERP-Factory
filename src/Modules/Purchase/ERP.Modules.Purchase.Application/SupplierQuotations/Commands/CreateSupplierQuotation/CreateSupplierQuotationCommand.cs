using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using RfqCompanyGuard = global::ERP.Modules.Purchase.Application.Rfqs.Services.RfqCompanyGuard;
using SupplierQuotationAggregate = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;
using SupplierQuotationLineInput = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotationLineInput;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CreateSupplierQuotation;

public sealed record CreateSupplierQuotationLineInput(Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId);

public sealed record CreateSupplierQuotationCommand(
    Guid RfqId,
    Guid SupplierId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ValidUntil,
    int DeliveryLeadTimeDays,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreateSupplierQuotationLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "SupplierQuotation";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSupplierQuotationCommandValidator : AbstractValidator<CreateSupplierQuotationCommand>
{
    public CreateSupplierQuotationCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.ValidUntil).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
        RuleFor(x => x.DeliveryLeadTimeDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountPercentage).InclusiveBetween(0, 100);
        });
    }
}

/// <summary>
/// Every line's ProductId must be present on the referenced Rfq's own Lines, and SupplierId must be among
/// the Rfq's own invited Suppliers - both cross-aggregate rules live here (Application layer), not inside
/// SupplierQuotation.Create, since aggregates never reference another aggregate directly.
/// </summary>
public sealed class CreateSupplierQuotationCommandHandler(
    ISupplierQuotationRepository supplierQuotationRepository,
    IRfqRepository rfqRepository,
    ICurrencyValidationService currencyValidationService,
    ITaxProfileService taxProfileService,
    ISupplierQuotationNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateSupplierQuotationCommand, Guid>
{
    public async Task<Guid> Handle(CreateSupplierQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Supplier Quotation.");

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        RfqCompanyGuard.EnsureBelongsToCompany(rfq, companyId);

        if (rfq.Suppliers.All(s => s.SupplierId != request.SupplierId))
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_SUPPLIER_NOT_INVITED", "The referenced Supplier was not invited to this RFQ.");
        }

        var rfqProductIds = rfq.Lines.Select(l => l.ProductId).ToHashSet();
        foreach (var line in request.Lines)
        {
            if (!rfqProductIds.Contains(line.ProductId))
            {
                throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_PRODUCT_NOT_ON_RFQ", $"Product '{line.ProductId}' is not on the referenced RFQ.");
            }
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists)
        {
            throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
        }

        if (!currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be Active.");
        }

        foreach (var line in request.Lines.Where(l => l.TaxProfileId.HasValue))
        {
            var taxProfile = await taxProfileService.GetAsync(line.TaxProfileId!.Value, cancellationToken);
            if (!taxProfile.Exists)
            {
                throw new DomainException("TAX_PROFILE_NOT_FOUND", $"The referenced Tax Profile '{line.TaxProfileId}' does not exist.");
            }

            if (!taxProfile.IsActive)
            {
                throw new BusinessRuleViolationException("TAX_PROFILE_NOT_ACTIVE", $"Tax Profile '{line.TaxProfileId}' must be Active.");
            }
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);
        var asOf = DateOnly.FromDateTime(DateTime.UtcNow);

        var lines = request.Lines
            .Select(l => new SupplierQuotationLineInput(l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId))
            .ToArray();

        var quotation = SupplierQuotationAggregate.Create(
            currentUser.TenantId, companyId, code, request.RfqId, request.SupplierId, request.CurrencyId, request.ExchangeRate,
            request.ValidUntil, asOf, request.DeliveryLeadTimeDays, request.Incoterms, request.PaymentTerms, request.Remark,
            lines, currentUser.UserId);

        supplierQuotationRepository.Add(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return quotation.Id;
    }
}
