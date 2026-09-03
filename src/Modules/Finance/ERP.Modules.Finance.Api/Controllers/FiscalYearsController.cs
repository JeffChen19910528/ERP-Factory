using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.FiscalYears.Commands.CloseFiscalPeriod;
using ERP.Modules.Finance.Application.FiscalYears.Commands.LockFiscalPeriod;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.FiscalYears.Commands.PrepareFiscalYearClosing;
using ERP.Modules.Finance.Application.FiscalYears.Commands.ReopenFiscalPeriod;
using ERP.Modules.Finance.Application.FiscalYears.Dtos;
using ERP.Modules.Finance.Application.FiscalYears.Queries.GetFiscalYearById;
using ERP.Modules.Finance.Application.FiscalYears.Queries.SearchFiscalYears;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Year Opening/Period lifecycle - direct, permission-gated Finance Manager actions, no Workflow approval
/// (docs/specifications/usecases/finance/GeneralLedger.md, Business Rule 14).
/// </summary>
[Route("api/v1/finance/fiscal-years")]
public sealed class FiscalYearsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceFiscalYearRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<FiscalYearDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchFiscalYearsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceFiscalYearRead)]
    [ProducesResponseType(typeof(ApiResponse<FiscalYearDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetFiscalYearByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceFiscalYearCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Open(OpenFiscalYearRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new OpenFiscalYearCommand(request.Code, request.StartDate, request.EndDate, request.PeriodCount), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/prepare-closing")]
    [Authorize(Policy = FinancePermissions.FinanceFiscalYearPrepareClosing)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> PrepareClosing(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new PrepareFiscalYearClosingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/periods/{periodId:guid}/close")]
    [Authorize(Policy = FinancePermissions.FinanceFiscalPeriodClose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClosePeriod(Guid id, Guid periodId, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseFiscalPeriodCommand(id, periodId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/periods/{periodId:guid}/lock")]
    [Authorize(Policy = FinancePermissions.FinanceFiscalPeriodLock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LockPeriod(Guid id, Guid periodId, CancellationToken cancellationToken)
    {
        await sender.Send(new LockFiscalPeriodCommand(id, periodId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/periods/{periodId:guid}/reopen")]
    [Authorize(Policy = FinancePermissions.FinanceFiscalPeriodReopen)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReopenPeriod(Guid id, Guid periodId, CancellationToken cancellationToken)
    {
        await sender.Send(new ReopenFiscalPeriodCommand(id, periodId), cancellationToken);
        return NoContent();
    }
}
