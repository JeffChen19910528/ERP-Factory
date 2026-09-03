using ERP.Modules.Customer.Application.Customers.Dtos;
using CustomerEntity = global::ERP.Modules.Customer.Domain.Customers.Customer;

namespace ERP.Modules.Customer.Application.Customers.Mapping;

public static class CustomerMapping
{
    public static CustomerDto ToDto(this CustomerEntity customer) => new(
        customer.Id,
        customer.Code,
        customer.Name,
        customer.ShortName,
        customer.Type.ToString(),
        customer.Category.ToString(),
        customer.Status.ToString(),
        customer.CreditLimit,
        customer.CreditRating.ToString(),
        customer.BlockedReason,
        customer.PreferredCurrencyId,
        customer.PreferredWarehouseId,
        customer.PreferredTaxProfileId,
        customer.Addresses.Select(a => new CustomerAddressDto(
            a.Id, a.Type.ToString(), a.Line1, a.Line2, a.City, a.State, a.PostalCode, a.CountryCode, a.IsPrimary)).ToArray(),
        customer.Contacts.Select(c => new CustomerContactDto(c.Id, c.Name, c.Title, c.Email?.Value, c.Phone, c.IsPrimary)).ToArray());
}
