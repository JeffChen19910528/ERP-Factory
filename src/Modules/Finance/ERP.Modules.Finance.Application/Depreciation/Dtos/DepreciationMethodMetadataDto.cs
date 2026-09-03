namespace ERP.Modules.Finance.Application.Depreciation.Dtos;

/// <summary>Static, read-only reference metadata for one of the four supported DepreciationMethod enum values
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model - "Depreciation Method").</summary>
public sealed record DepreciationMethodMetadataDto(
    string Method, string DisplayName, bool RequiresUsefulLifeMonths, bool RequiresDepreciationRate, bool RequiresTotalProductionUnits,
    string Description);
