using CustomerType = global::ERP.Modules.Customer.Domain.Customers.CustomerType;
using CustomerCategory = global::ERP.Modules.Customer.Domain.Customers.CustomerCategory;
using CustomerAddressType = global::ERP.Modules.Customer.Domain.Customers.CustomerAddressType;
using CreditRating = global::ERP.Modules.Customer.Domain.Customers.CreditRating;

namespace ERP.Modules.Customer.Api.Contracts;

public sealed record CreateCustomerRequest(string Code, string Name, CustomerType Type, CustomerCategory Category);

public sealed record UpdateCustomerRequest(string Name, string? ShortName, string? TaxNumber, string? BusinessNumber);

public sealed record SetCustomerPreferencesRequest(Guid? CurrencyId, Guid? WarehouseId, Guid? TaxProfileId);

public sealed record BlockCustomerRequest(string Reason);

public sealed record ChangeCreditLimitRequest(decimal NewCreditLimit);

public sealed record ChangeCreditRatingRequest(CreditRating NewRating);

public sealed record AddCustomerAddressRequest(
    CustomerAddressType Type, string Line1, string? Line2, string City, string? State, string PostalCode, string CountryCode, bool IsPrimary);

public sealed record AddCustomerContactRequest(string Name, string? Title, string? Email, string? Phone, bool IsPrimary);
