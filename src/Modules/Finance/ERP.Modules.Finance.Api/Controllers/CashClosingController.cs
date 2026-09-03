using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Cash.Commands.CloseCashPeriod;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// "Cash Closing" - a readiness-gate-only record locking one Cash Account's own Fiscal Period against new
/// postings, once a Completed Cash Reconciliation already covers it (docs/specifications/usecases/finance/
/// CashManagement.md, "Cash Closing").
/// </summary>
[Route("api/v1/finance/cash-closings")]
public sealed class CashClosingController(ISender sender) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceCashClosingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Close(CloseCashPeriodRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CloseCashPeriodCommand(request.CashAccountId, request.FiscalPeriodId), cancellationToken);
        return Created(string.Empty, ApiResponse<Guid>.Ok(id));
    }
}
