using ERP.Modules.Tax.Application.TaxProfiles.Dtos;
using ERP.Modules.Tax.Domain.TaxProfiles;

namespace ERP.Modules.Tax.Application.TaxProfiles.Mapping;

public static class TaxProfileMapping
{
    public static TaxProfileDto ToDto(this TaxProfile profile) => new(
        profile.Id,
        profile.Code,
        profile.Name,
        profile.Type.ToString(),
        profile.Status.ToString(),
        profile.Rates
            .OrderByDescending(r => r.EffectiveDate)
            .Select(r => new TaxRateDto(r.Id, r.Rate, r.EffectiveDate, r.ExpiryDate))
            .ToArray());
}
