namespace ERP.Modules.Organization.Application.Companies.Dtos;

public sealed record CompanyDto(
    Guid Id,
    string Code,
    string Name,
    string? ShortName,
    string? EnglishName,
    string BusinessNumber,
    string TaxNumber,
    Guid CurrencyId,
    Guid LanguageId,
    Guid CountryId,
    Guid TimezoneId,
    string Status);
