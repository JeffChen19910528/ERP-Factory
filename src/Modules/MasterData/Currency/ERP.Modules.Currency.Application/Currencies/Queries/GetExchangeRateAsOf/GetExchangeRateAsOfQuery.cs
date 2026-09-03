using ERP.BuildingBlocks.Application.Queries;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Queries.GetExchangeRateAsOf;

/// <summary>Backs the public "resolve rate frozen at a point in time" read other modules (Sales/Purchase/Finance) will call once they exist.</summary>
public sealed record GetExchangeRateAsOfQuery(Guid CurrencyId, DateOnly AsOfDate) : IQuery<decimal>;

public sealed class GetExchangeRateAsOfQueryHandler(CurrencyRepository currencyRepository)
    : IRequestHandler<GetExchangeRateAsOfQuery, decimal>
{
    public async Task<decimal> Handle(GetExchangeRateAsOfQuery request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        var rate = currency.GetRateAsOf(request.AsOfDate)
            ?? throw new EntityNotFoundException("CurrencyExchangeRate", $"{request.CurrencyId} as of {request.AsOfDate:yyyy-MM-dd}");

        return rate.Rate;
    }
}
