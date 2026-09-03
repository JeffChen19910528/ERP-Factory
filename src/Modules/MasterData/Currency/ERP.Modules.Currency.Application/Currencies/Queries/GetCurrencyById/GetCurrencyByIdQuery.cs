using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Currency.Application.Currencies.Dtos;
using ERP.Modules.Currency.Application.Currencies.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Queries.GetCurrencyById;

public sealed record GetCurrencyByIdQuery(Guid CurrencyId) : IQuery<CurrencyDto>;

public sealed class GetCurrencyByIdQueryHandler(CurrencyRepository currencyRepository)
    : IRequestHandler<GetCurrencyByIdQuery, CurrencyDto>
{
    public async Task<CurrencyDto> Handle(GetCurrencyByIdQuery request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        return currency.ToDto();
    }
}
