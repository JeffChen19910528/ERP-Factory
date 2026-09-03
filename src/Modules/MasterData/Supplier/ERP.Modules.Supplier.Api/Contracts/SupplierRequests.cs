using SupplierType = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierType;
using SupplierCategory = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierCategory;
using SupplierAddressType = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierAddressType;
using SupplierRating = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierRating;

namespace ERP.Modules.Supplier.Api.Contracts;

public sealed record CreateSupplierRequest(string Code, string Name, SupplierType Type, SupplierCategory Category);

public sealed record UpdateSupplierRequest(string Name, string? ShortName, string? TaxNumber, string? BusinessNumber);

public sealed record SetSupplierPreferencesRequest(Guid? CurrencyId, Guid? TaxProfileId);

public sealed record BlockSupplierRequest(string Reason);

public sealed record ChangePaymentTermRequest(int PaymentTermDays);

public sealed record ChangeRatingRequest(SupplierRating NewRating);

public sealed record AddSupplierAddressRequest(
    SupplierAddressType Type, string Line1, string? Line2, string City, string? State, string PostalCode, string CountryCode, bool IsPrimary);

public sealed record AddSupplierContactRequest(string Name, string? Title, string? Email, string? Phone, bool IsPrimary);
