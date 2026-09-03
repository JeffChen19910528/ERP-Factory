using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CreateSupplierQuotation;

namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreateSupplierQuotationRequest(
    Guid RfqId,
    Guid SupplierId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ValidUntil,
    int DeliveryLeadTimeDays,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreateSupplierQuotationLineInput> Lines);

public sealed record ReviseSupplierQuotationRequest(DateOnly NewValidUntil);
