using ERP.Modules.Tax.Domain.TaxProfiles;

namespace ERP.Modules.Tax.Api.Contracts;

public sealed record CreateTaxProfileRequest(string Code, string Name, TaxType Type);

public sealed record UpdateTaxProfileRequest(string Name);

public sealed record AddTaxRateRequest(decimal Rate, DateOnly EffectiveDate, DateOnly? ExpiryDate);
