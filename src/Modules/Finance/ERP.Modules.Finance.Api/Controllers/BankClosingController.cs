using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Bank.Commands.CloseBankPeriod;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// "Bank Closing" - a readiness-gate-only record locking one Bank Account's own Fiscal Period against new
/// postings, once a Completed Bank Reconciliation already covers it (docs/specifications/usecases/finance/
/// BankManagement.md, "Bank Closing").
/// </summary>
[Route("api/v1/finance/bank-closings")]
public sealed class BankClosingController(ISender sender) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceBankClosingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Close(CloseBankPeriodRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CloseBankPeriodCommand(request.BankAccountId, request.FiscalPeriodId), cancellationToken);
        return Created(string.Empty, ApiResponse<Guid>.Ok(id));
    }
}
