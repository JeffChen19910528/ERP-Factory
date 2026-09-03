using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Budget.Commands.AddBudgetLine;
using ERP.Modules.Finance.Application.Budget.Commands.AllocateLines;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetRevision;
using ERP.Modules.Finance.Application.Budget.Commands.FreezeBudgetVersion;
using ERP.Modules.Finance.Application.Budget.Commands.SubmitBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetDefinitionById;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetUtilization;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVariance;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVsActual;
using ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Budget owns planning and control data only - it never writes to General Ledger, Journal or Voucher, and
/// never creates a Journal Entry; Actual is always derived read-only from the existing LedgerBalance
/// projection (docs/specifications/usecases/finance/BudgetManagement.md). Approve/Reject are never
/// Finance-specific actions here: the Workflow module's own generic
/// `PATCH /api/v1/core/workflow/{id}/approve|reject` endpoints are the only path, gated by Workflow's own
/// `Workflow.Approve`/`Workflow.Reject` policies - exactly the precedent Voucher already set.
/// </summary>
[Route("api/v1/finance/budget-definitions")]
public sealed class BudgetDefinitionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BudgetDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fiscalYearId, [FromQuery] string? scenario,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchBudgetDefinitionsQuery(currentUser.RequireCompanyId(), parameters, fiscalYearId, scenario, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRead)]
    [ProducesResponseType(typeof(ApiResponse<BudgetDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBudgetDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceBudgetCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBudgetDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBudgetDefinitionCommand(request.Name, request.FiscalYearId, request.Scenario, request.Description), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetCreate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddLine(Guid id, AddBudgetLineRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddBudgetLineCommand(id, request.Line), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/lines")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetCreate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AllocateLines(Guid id, AllocateBudgetLinesRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AllocateLinesCommand(id, request.Lines), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitBudgetDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/freeze")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetFreeze)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Freeze(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new FreezeBudgetVersionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revise")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRevise)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revise(Guid id, CancellationToken cancellationToken)
    {
        var newVersionId = await sender.Send(new CreateBudgetRevisionCommand(id), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(newVersionId));
    }

    [HttpGet("{id:guid}/budget-vs-actual")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRead)]
    [ProducesResponseType(typeof(ApiResponse<BudgetVsActualDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BudgetVsActual(
        Guid id, [FromQuery] Guid? budgetVersionId, [FromQuery] Guid? fiscalPeriodId, [FromQuery] Guid? departmentId,
        [FromQuery] BudgetCategory? category, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetBudgetVsActualQuery(id, budgetVersionId, fiscalPeriodId, departmentId, category), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/utilization")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRead)]
    [ProducesResponseType(typeof(ApiResponse<BudgetUtilizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Utilization(
        Guid id, [FromQuery] Guid? budgetVersionId, [FromQuery] Guid? fiscalPeriodId, [FromQuery] Guid? departmentId,
        [FromQuery] BudgetCategory? category, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetBudgetUtilizationQuery(id, budgetVersionId, fiscalPeriodId, departmentId, category), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/variance")]
    [Authorize(Policy = FinancePermissions.FinanceBudgetRead)]
    [ProducesResponseType(typeof(ApiResponse<BudgetVarianceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Variance(
        Guid id, [FromQuery] Guid? budgetVersionId, [FromQuery] Guid? fiscalPeriodId, [FromQuery] Guid? departmentId,
        [FromQuery] BudgetCategory? category, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetBudgetVarianceQuery(id, budgetVersionId, fiscalPeriodId, departmentId, category), cancellationToken);
        return Success(result);
    }
}
