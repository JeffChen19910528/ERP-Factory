using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetVendorStatement;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>Aging and Vendor Statement - both computed reads, never stored state (docs/specifications/
/// usecases/finance/AccountsPayable.md, Business Rule 9/10).</summary>
[Route("api/v1/finance/accounts-payable")]
public sealed class AccountsPayableController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("aging")]
    [Authorize(Policy = FinancePermissions.FinanceAccountsPayableRead)]
    [ProducesResponseType(typeof(ApiResponse<AccountsPayableAgingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAging([FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAccountsPayableAgingQuery(currentUser.RequireCompanyId(), asOfDate), cancellationToken);
        return Success(result);
    }

    [HttpGet("vendor-statement")]
    [Authorize(Policy = FinancePermissions.FinanceAccountsPayableRead)]
    [ProducesResponseType(typeof(ApiResponse<VendorStatementDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorStatement(
        [FromQuery] Guid supplierId, [FromQuery] DateOnly dateFrom, [FromQuery] DateOnly dateTo, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetVendorStatementQuery(currentUser.RequireCompanyId(), supplierId, dateFrom, dateTo), cancellationToken);
        return Success(result);
    }
}
