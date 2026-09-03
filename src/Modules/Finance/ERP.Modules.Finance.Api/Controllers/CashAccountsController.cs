using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Cash.Commands.ActivateCashAccount;
using ERP.Modules.Finance.Application.Cash.Commands.CloseCashAccount;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAccount;
using ERP.Modules.Finance.Application.Cash.Commands.DeactivateCashAccount;
using ERP.Modules.Finance.Application.Cash.Commands.UpdateCashAccount;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashAccountById;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashAccounts;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Cash owns Cash Accounts and their Cash Transactions only - Cash never updates General Ledger directly
/// (docs/specifications/usecases/finance/CashManagement.md).
/// </summary>
[Route("api/v1/finance/cash-accounts")]
public sealed class CashAccountsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CashAccountDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? cashAccountType, [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCashAccountsQuery(currentUser.RequireCompanyId(), parameters, cashAccountType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<CashAccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCashAccountByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/balance")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<CashBalanceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBalance(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCashBalanceQuery(currentUser.RequireCompanyId(), id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCashAccountRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashAccountCommand(
                request.AccountCode, request.AccountName, request.CashAccountType, request.LinkedGlAccountId, request.CurrencyId,
                request.Custodian, request.OpeningBalance),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCashAccountRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateCashAccountCommand(id, request.AccountName, request.Custodian), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCashAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCashAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = FinancePermissions.FinanceCashAccountClose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseCashAccountCommand(id), cancellationToken);
        return NoContent();
    }
}
