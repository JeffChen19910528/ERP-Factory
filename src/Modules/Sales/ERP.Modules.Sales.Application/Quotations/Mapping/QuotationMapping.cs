using ERP.Modules.Sales.Application.Quotations.Dtos;
using QuotationEntity = global::ERP.Modules.Sales.Domain.Quotations.Quotation;

namespace ERP.Modules.Sales.Application.Quotations.Mapping;

public static class QuotationMapping
{
    public static QuotationDto ToDto(this QuotationEntity quotation) => new(
        quotation.Id,
        quotation.Code,
        quotation.CustomerId,
        quotation.WarehouseId,
        quotation.CurrencyId,
        quotation.ExchangeRate,
        quotation.QuotationDate,
        quotation.ExpiryDate,
        quotation.SalespersonId,
        quotation.DepartmentId,
        quotation.Remark,
        quotation.Status.ToString(),
        quotation.ConvertedSalesOrderId,
        quotation.WorkflowInstanceId,
        quotation.TotalAmount,
        quotation.Lines.Select(l => new QuotationLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId, l.Remark, l.LineTotal)).ToArray());
}
