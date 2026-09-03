using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationMethods;

/// <summary>A static, hardcoded list of the four supported DepreciationMethod enum values and their own
/// required/optional parameters - no persistence, purely descriptive reference data (docs/specifications/
/// usecases/finance/DepreciationManagement.md, Domain Model - "Depreciation Method").</summary>
public sealed record GetDepreciationMethodsQuery : IQuery<IReadOnlyList<DepreciationMethodMetadataDto>>;

public sealed class GetDepreciationMethodsQueryHandler : IRequestHandler<GetDepreciationMethodsQuery, IReadOnlyList<DepreciationMethodMetadataDto>>
{
    private static readonly IReadOnlyList<DepreciationMethodMetadataDto> Methods =
    [
        new("StraightLine", "Straight-Line", true, false, false, "(DepreciableBase - ResidualValue) / TotalPeriods, flat every period."),
        new(
            "DecliningBalance", "Declining Balance", true, true, false,
            "NetBookValueAtPeriodStart x DepreciationRate, capped so the schedule terminates exactly at Residual Value."),
        new(
            "DoubleDecliningBalance", "Double Declining Balance", true, false, false,
            "Identical mechanics to Declining Balance with DepreciationRate fixed at 2 / UsefulLifeYears."),
        new(
            "UnitsOfProduction", "Units of Production", false, false, true,
            "(DepreciableBase - ResidualValue) x (ActualUnitsProduced / TotalProductionUnits) for the period being posted.")
    ];

    public Task<IReadOnlyList<DepreciationMethodMetadataDto>> Handle(GetDepreciationMethodsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Methods);
}
