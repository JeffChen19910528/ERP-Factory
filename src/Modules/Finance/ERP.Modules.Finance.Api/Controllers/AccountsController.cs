using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Accounts.Commands.ActivateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.CloseAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.DeactivateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.ReparentAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.UpdateAccount;
using ERP.Modules.Finance.Application.Accounts.Dtos;
using ERP.Modules.Finance.Application.Accounts.Queries.GetAccountById;
using ERP.Modules.Finance.Application.Accounts.Queries.GetAccountTree;
using ERP.Modules.Finance.Application.Accounts.Queries.SearchAccounts;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Chart of Accounts CRUD is direct, permission-gated Finance Manager/Controller action - no Workflow
/// approval (Business Rule 12, docs/specifications/usecases/finance/ChartOfAccounts.md). Status transitions
/// are explicit endpoints, never a raw PUT of the Status field. ParentAccountId changes only via the
/// dedicated Reparent endpoint, never through Update (Constraints).
/// </summary>
[Route("api/v1/finance/accounts")]
public sealed class AccountsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AccountDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? parentAccountId, [FromQuery] AccountGroup? accountGroup,
        [FromQuery] AccountCategory? accountCategory, [FromQuery] AccountType? accountType, [FromQuery] AccountStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchAccountsQuery(
                currentUser.RequireCompanyId(), parameters, parentAccountId, accountGroup, accountCategory, accountType, status),
            cancellationToken);
        return Success(result);
    }

    [HttpGet("tree")]
    [Authorize(Policy = FinancePermissions.FinanceAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountTreeNodeDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTree([FromQuery] Guid? rootAccountId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAccountTreeQuery(rootAccountId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceAccountRead)]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAccountByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceAccountCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateAccountCommand(
                request.AccountCode, request.AccountName, request.AccountGroup, request.AccountCategory, request.AccountType,
                request.ParentAccountId, request.IsPostingAllowed, request.CurrencyId, request.EffectiveDate, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceAccountUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateAccountCommand(
                id, request.AccountName, request.AccountCategory, request.AccountType, request.IsPostingAllowed, request.CurrencyId,
                request.Remark),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reparent")]
    [Authorize(Policy = FinancePermissions.FinanceAccountReparent)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reparent(Guid id, ReparentAccountRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReparentAccountCommand(id, request.NewParentAccountId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = FinancePermissions.FinanceAccountActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = FinancePermissions.FinanceAccountDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateAccountCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = FinancePermissions.FinanceAccountClose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseAccountCommand(id), cancellationToken);
        return NoContent();
    }
}
