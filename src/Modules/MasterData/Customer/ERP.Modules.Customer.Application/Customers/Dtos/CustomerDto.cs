namespace ERP.Modules.Customer.Application.Customers.Dtos;

public sealed record CustomerAddressDto(Guid Id, string Type, string Line1, string? Line2, string City, string? State, string PostalCode, string CountryCode, bool IsPrimary);

public sealed record CustomerContactDto(Guid Id, string Name, string? Title, string? Email, string? Phone, bool IsPrimary);

public sealed record CustomerDto(
    Guid Id,
    string Code,
    string Name,
    string? ShortName,
    string Type,
    string Category,
    string Status,
    decimal CreditLimit,
    string CreditRating,
    string? BlockedReason,
    Guid? PreferredCurrencyId,
    Guid? PreferredWarehouseId,
    Guid? PreferredTaxProfileId,
    IReadOnlyCollection<CustomerAddressDto> Addresses,
    IReadOnlyCollection<CustomerContactDto> Contacts);
