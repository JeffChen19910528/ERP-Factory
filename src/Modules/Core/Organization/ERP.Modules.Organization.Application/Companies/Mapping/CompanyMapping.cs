using ERP.Modules.Organization.Application.Companies.Dtos;
using ERP.Modules.Organization.Domain.Companies;

namespace ERP.Modules.Organization.Application.Companies.Mapping;

public static class CompanyMapping
{
    public static CompanyDto ToDto(this Company company) => new(
        company.Id,
        company.Code,
        company.Name,
        company.ShortName,
        company.EnglishName,
        company.BusinessNumber,
        company.TaxNumber,
        company.CurrencyId,
        company.LanguageId,
        company.CountryId,
        company.TimezoneId,
        company.Status.ToString());
}
