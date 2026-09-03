using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Commands.ImportBankStatement;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankStatementById;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankStatements;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Imports an external CSV Bank Statement (Date, Description, Amount, Reference columns) and exposes it for
/// Reconciliation - idempotent by construction (docs/specifications/usecases/finance/BankManagement.md,
/// Business Rule 8). A Bank Statement is append-only once persisted - never edited, only superseded by a
/// fresh import.
/// </summary>
[Route("api/v1/finance/bank-statements")]
public sealed class BankStatementsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceBankStatementRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BankStatementDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? bankAccountId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchBankStatementsQuery(currentUser.RequireCompanyId(), parameters, bankAccountId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBankStatementRead)]
    [ProducesResponseType(typeof(ApiResponse<BankStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBankStatementByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("import")]
    [Authorize(Policy = FinancePermissions.FinanceBankStatementImport)]
    [ProducesResponseType(typeof(ApiResponse<ImportBankStatementResultDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Import(
        [FromForm] Guid bankAccountId, [FromForm] DateOnly statementDate, [FromForm] DateOnly periodStartDate,
        [FromForm] DateOnly periodEndDate, [FromForm] decimal openingBalance, [FromForm] decimal closingBalance, IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);

        var result = await sender.Send(
            new ImportBankStatementCommand(
                bankAccountId, statementDate, periodStartDate, periodEndDate, openingBalance, closingBalance, file.FileName,
                stream.ToArray()),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.BankStatementId }, ApiResponse<ImportBankStatementResultDto>.Ok(result));
    }
}
