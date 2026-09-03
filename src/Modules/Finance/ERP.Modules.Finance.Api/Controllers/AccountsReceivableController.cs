using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerStatement;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>Aging and Customer Statement - both computed reads, never stored state (docs/specifications/
/// usecases/finance/AccountsReceivable.md, Business Rule 9/10).</summary>
[Route("api/v1/finance/accounts-receivable")]
public sealed class AccountsReceivableController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("aging")]
    [Authorize(Policy = FinancePermissions.FinanceAccountsReceivableRead)]
    [ProducesResponseType(typeof(ApiResponse<AccountsReceivableAgingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAging([FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAccountsReceivableAgingQuery(currentUser.RequireCompanyId(), asOfDate), cancellationToken);
        return Success(result);
    }

    [HttpGet("customer-statement")]
    [Authorize(Policy = FinancePermissions.FinanceAccountsReceivableRead)]
    [ProducesResponseType(typeof(ApiResponse<CustomerStatementDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCustomerStatement(
        [FromQuery] Guid customerId, [FromQuery] DateOnly dateFrom, [FromQuery] DateOnly dateTo, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerStatementQuery(currentUser.RequireCompanyId(), customerId, dateFrom, dateTo), cancellationToken);
        return Success(result);
    }
}
