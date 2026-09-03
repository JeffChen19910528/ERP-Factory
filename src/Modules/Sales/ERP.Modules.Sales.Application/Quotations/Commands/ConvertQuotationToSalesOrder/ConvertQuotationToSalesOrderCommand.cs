using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.Quotations.Commands.ConvertQuotationToSalesOrder;

/// <summary>
/// Converts an Approved Quotation into a new SalesOrder. Quotation and SalesOrder are separate
/// aggregates, so this is two saves within one handler rather than one transaction across two
/// aggregates (module-boundary-standard.md's Aggregate Rule: "One Aggregate, One Transaction" -
/// acceptable here because both aggregates live in the same module/DbContext, unlike a genuine
/// cross-module operation which would have to go through events). The Sales Order code is generated
/// the same way as a direct CreateSalesOrderCommand (ISalesOrderNumberService) - not caller input.
/// </summary>
public sealed record ConvertQuotationToSalesOrderCommand(Guid QuotationId, DateOnly DeliveryDate)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Quotation";
    public string Action => "Convert";
    public string? EntityId => QuotationId.ToString();
}

public sealed class ConvertQuotationToSalesOrderCommandValidator : AbstractValidator<ConvertQuotationToSalesOrderCommand>
{
    public ConvertQuotationToSalesOrderCommandValidator() => RuleFor(x => x.QuotationId).NotEmpty();
}

public sealed class ConvertQuotationToSalesOrderCommandHandler(
    QuotationRepository quotationRepository,
    SalesOrderRepository salesOrderRepository,
    ISalesOrderNumberService salesOrderNumberService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ConvertQuotationToSalesOrderCommand, Guid>
{
    public async Task<Guid> Handle(ConvertQuotationToSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var quotation = await quotationRepository.GetByIdAsync(request.QuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("Quotation", request.QuotationId);

        var code = await salesOrderNumberService.NextAsync(quotation.CompanyId, quotation.QuotationDate, cancellationToken);

        var salesOrder = SalesOrderAggregate.Create(
            quotation.TenantId, quotation.CompanyId, code, quotation.CustomerId, quotation.WarehouseId,
            quotation.CurrencyId, null, quotation.ExchangeRate, quotation.QuotationDate, request.DeliveryDate,
            quotation.SalespersonId, quotation.DepartmentId, null, quotation.Id, quotation.Remark, currentUser.UserId);

        foreach (var line in quotation.Lines)
        {
            salesOrder.AddLine(line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPercentage, line.TaxProfileId, null, line.Remark, currentUser.UserId);
        }

        salesOrder.ConfirmCreated();
        salesOrderRepository.Add(salesOrder);

        quotation.MarkConverted(salesOrder.Id, currentUser.UserId);
        quotationRepository.Update(quotation);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return salesOrder.Id;
    }
}
