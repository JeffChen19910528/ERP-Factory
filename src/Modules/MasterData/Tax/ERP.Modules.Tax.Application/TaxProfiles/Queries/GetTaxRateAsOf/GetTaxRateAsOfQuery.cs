using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Queries.GetTaxRateAsOf;

/// <summary>Public read other modules (Sales/Purchase/Finance) will call once they exist to resolve the applicable tax rate for a transaction date.</summary>
public sealed record GetTaxRateAsOfQuery(Guid TaxProfileId, DateOnly AsOfDate) : IQuery<decimal>;

public sealed class GetTaxRateAsOfQueryHandler(ITaxProfileRepository taxProfileRepository)
    : IRequestHandler<GetTaxRateAsOfQuery, decimal>
{
    public async Task<decimal> Handle(GetTaxRateAsOfQuery request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        var rate = profile.GetRateAsOf(request.AsOfDate)
            ?? throw new EntityNotFoundException("TaxRate", $"{request.TaxProfileId} as of {request.AsOfDate:yyyy-MM-dd}");

        return rate.Rate;
    }
}
