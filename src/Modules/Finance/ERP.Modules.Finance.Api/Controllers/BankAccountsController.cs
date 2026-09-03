using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Bank.Commands.ActivateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.CloseBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.DeactivateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.UpdateBankAccount;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankAccountById;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankAccounts;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Bank Management owns Bank Accounts and their Bank Transactions/Statements/Reconciliations only - it never
/// updates General Ledger directly (docs/specifications/usecases/finance/BankManagement.md).
/// </summary>
[Route("api/v1/finance/bank-accounts")]
public sealed class BankAccountsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BankAccountDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchBankAccountsQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<BankAccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBankAccountByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/balance")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<BankBalanceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBalance(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBankBalanceQuery(currentUser.RequireCompanyId(), id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBankAccountRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankAccountCommand(
                request.AccountCode, request.AccountName, request.BankName, request.BranchName, request.AccountNumber, request.Iban,
                request.SwiftCode, request.LinkedGlAccountId, request.CurrencyId, request.OpeningBalance, request.OpeningBalanceDate),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateBankAccountRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateBankAccountCommand(id, request.AccountName, request.BankName, request.BranchName, request.SwiftCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateBankAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateBankAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = FinancePermissions.FinanceBankAccountClose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseBankAccountCommand(id), cancellationToken);
        return NoContent();
    }
}
