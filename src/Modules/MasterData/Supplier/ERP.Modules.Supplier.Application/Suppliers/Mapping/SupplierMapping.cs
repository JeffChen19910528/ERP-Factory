using ERP.Modules.Supplier.Application.Suppliers.Dtos;
using SupplierEntity = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.Application.Suppliers.Mapping;

public static class SupplierMapping
{
    public static SupplierDto ToDto(this SupplierEntity supplier) => new(
        supplier.Id,
        supplier.Code,
        supplier.Name,
        supplier.ShortName,
        supplier.Type.ToString(),
        supplier.Category.ToString(),
        supplier.Status.ToString(),
        supplier.PaymentTermDays,
        supplier.Rating.ToString(),
        supplier.BlockedReason,
        supplier.PreferredCurrencyId,
        supplier.PreferredTaxProfileId,
        supplier.Addresses.Select(a => new SupplierAddressDto(
            a.Id, a.Type.ToString(), a.Line1, a.Line2, a.City, a.State, a.PostalCode, a.CountryCode, a.IsPrimary)).ToArray(),
        supplier.Contacts.Select(c => new SupplierContactDto(c.Id, c.Name, c.Title, c.Email?.Value, c.Phone, c.IsPrimary)).ToArray());
}
