namespace ERP.Modules.Organization.Api.Contracts;

public sealed record CreateCompanyRequest(
    string Code,
    string Name,
    string BusinessNumber,
    string TaxNumber,
    Guid CurrencyId,
    Guid LanguageId,
    Guid CountryId,
    Guid TimezoneId);

public sealed record UpdateCompanyRequest(string Name, string? ShortName, string? EnglishName, string? LegalName);

public sealed record CreateDepartmentRequest(Guid CompanyId, string Code, string Name, Guid? ParentDepartmentId);

public sealed record UpdateDepartmentRequest(string Name, Guid? ManagerId);

public sealed record ReparentDepartmentRequest(Guid? NewParentDepartmentId);
