namespace ERP.Modules.Supplier.Application.Suppliers.Dtos;

public sealed record SupplierAddressDto(Guid Id, string Type, string Line1, string? Line2, string City, string? State, string PostalCode, string CountryCode, bool IsPrimary);

public sealed record SupplierContactDto(Guid Id, string Name, string? Title, string? Email, string? Phone, bool IsPrimary);

public sealed record SupplierDto(
    Guid Id,
    string Code,
    string Name,
    string? ShortName,
    string Type,
    string Category,
    string Status,
    int PaymentTermDays,
    string Rating,
    string? BlockedReason,
    Guid? PreferredCurrencyId,
    Guid? PreferredTaxProfileId,
    IReadOnlyCollection<SupplierAddressDto> Addresses,
    IReadOnlyCollection<SupplierContactDto> Contacts);
