using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Currency.Api.Contracts;
using ERP.Modules.Currency.Application.Currencies.Commands.ActivateCurrency;
using ERP.Modules.Currency.Application.Currencies.Commands.AddExchangeRate;
using ERP.Modules.Currency.Application.Currencies.Commands.ArchiveCurrency;
using ERP.Modules.Currency.Application.Currencies.Commands.CreateCurrency;
using ERP.Modules.Currency.Application.Currencies.Commands.DeactivateCurrency;
using ERP.Modules.Currency.Application.Currencies.Commands.UpdateCurrency;
using ERP.Modules.Currency.Application.Currencies.Dtos;
using ERP.Modules.Currency.Application.Currencies.Queries.GetCurrencyById;
using ERP.Modules.Currency.Application.Currencies.Queries.GetExchangeRateAsOf;
using ERP.Modules.Currency.Application.Currencies.Queries.SearchCurrencies;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Currency.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Currency.Api.Controllers;

[Route("api/v1/master/currencies")]
public sealed class CurrenciesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = CurrencyPermissions.CurrencyRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CurrencyDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCurrenciesQuery(currentUser.TenantId, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = CurrencyPermissions.CurrencyRead)]
    [ProducesResponseType(typeof(ApiResponse<CurrencyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrencyByIdQuery(id), cancellationToken);
        return Success(result);
    }

    /// <summary>Public read other modules (Sales/Purchase/Finance) call once they exist to resolve the rate frozen at a point in time.</summary>
    [HttpGet("{id:guid}/exchange-rate")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetExchangeRateAsOf(Guid id, [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
    {
        var rate = await sender.Send(new GetExchangeRateAsOfQuery(id, asOfDate), cancellationToken);
        return Success(rate);
    }

    [HttpPost]
    [Authorize(Policy = CurrencyPermissions.CurrencyCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCurrencyRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateCurrencyCommand(request.Code, request.Name, request.Symbol, request.DecimalPlaces), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = CurrencyPermissions.CurrencyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCurrencyRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateCurrencyCommand(id, request.Name, request.Symbol), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = CurrencyPermissions.CurrencyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCurrencyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = CurrencyPermissions.CurrencyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCurrencyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = CurrencyPermissions.CurrencyDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCurrencyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/exchange-rates")]
    [Authorize(Policy = CurrencyPermissions.CurrencyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddExchangeRate(Guid id, AddExchangeRateRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddExchangeRateCommand(id, request.EffectiveDate, request.Rate), cancellationToken);
        return NoContent();
    }
}
