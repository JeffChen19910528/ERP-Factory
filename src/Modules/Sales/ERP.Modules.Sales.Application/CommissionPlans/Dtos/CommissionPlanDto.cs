namespace ERP.Modules.Sales.Application.CommissionPlans.Dtos;

public sealed record CommissionRateTierDto(decimal FromAmount, decimal? ToAmount, decimal RatePercentage);

public sealed record CommissionPlanDto(
    Guid Id,
    string Code,
    string Name,
    Guid? SalespersonId,
    string? SalespersonCategory,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<CommissionRateTierDto> Tiers,
    string Status,
    int Version,
    Guid? PreviousVersionId,
    Guid? RuleDefinitionId,
    DateTimeOffset CreatedAt);
