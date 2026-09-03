using ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using SupplierQuotationEntity = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Mapping;

public static class SupplierQuotationMapping
{
    public static SupplierQuotationDto ToDto(this SupplierQuotationEntity quotation)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveStatus = SupplierQuotationEffectiveStatusCalculator.Compute(quotation.Status, quotation.ValidUntil, today);

        return new SupplierQuotationDto(
            quotation.Id,
            quotation.Code,
            quotation.RfqId,
            quotation.SupplierId,
            quotation.PreviousSupplierQuotationId,
            quotation.CurrencyId,
            quotation.ExchangeRate,
            quotation.ValidUntil,
            quotation.DeliveryLeadTimeDays,
            quotation.Incoterms,
            quotation.PaymentTerms,
            quotation.Remark,
            effectiveStatus.ToString(),
            quotation.WorkflowInstanceId,
            quotation.Lines.Select(l => new SupplierQuotationLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId, l.LineTotal)).ToArray());
    }
}
