using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.PostJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Commands.ReverseJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalEntryById;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using ERP.Modules.Finance.Application.JournalEntries.Queries.SearchJournalEntries;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Manual Journal Entry Create/Post/Reverse - direct, permission-gated Finance Manager actions, no Workflow
/// approval (docs/specifications/usecases/finance/GeneralLedger.md, Business Rule 14). The exact same
/// commands Finance's own automatic Inventory-event postings use internally (Business Rule 13).
/// </summary>
[Route("api/v1/finance/journal-entries")]
public sealed class JournalEntriesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<JournalEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fiscalPeriodId, [FromQuery] string? status,
        [FromQuery] string? journalType, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchJournalEntriesQuery(currentUser.RequireCompanyId(), parameters, fiscalPeriodId, status, journalType), cancellationToken);
        return Success(result);
    }

    /// <summary>The Journal Register (docs/specifications/usecases/finance/Journal.md) - reuses
    /// Finance.JournalEntry.Read, the same permission SearchJournalEntries/GetById already require (Business
    /// Rule 5 - no new permission for a read-only view over the same aggregate).</summary>
    [HttpGet("register")]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryRead)]
    [ProducesResponseType(typeof(ApiResponse<JournalRegisterDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRegister(
        [FromQuery] Guid? fiscalPeriodId, [FromQuery] DateOnly? dateFrom, [FromQuery] DateOnly? dateTo, [FromQuery] string? journalType,
        [FromQuery] string? status, [FromQuery] Guid? accountId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetJournalRegisterQuery(currentUser.RequireCompanyId(), fiscalPeriodId, dateFrom, dateTo, journalType, status, accountId),
            cancellationToken);
        return Success(result);
    }

    /// <summary>General Ledger Detail / Account Statement (Financial Reports sprint,
    /// docs/specifications/usecases/finance/FinancialReports.md) - one Account's own transaction-level detail
    /// across one Fiscal Period, with a running balance. Reuses Finance.JournalEntry.Read, the same
    /// permission Search/GetById/Register already require.</summary>
    [HttpGet("general-ledger-detail")]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryRead)]
    [ProducesResponseType(typeof(ApiResponse<GeneralLedgerDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGeneralLedgerDetail([FromQuery] Guid accountId, [FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetGeneralLedgerDetailQuery(accountId, fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryRead)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetJournalEntryByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateJournalEntryRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateJournalEntryCommand(
                request.FiscalPeriodId, request.PostingDate, request.Description, request.SourceReferenceType,
                request.SourceReferenceId, request.Lines, request.JournalType),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryPost)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Post(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new PostJournalEntryCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceJournalEntryReverse)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Reverse(Guid id, ReverseJournalEntryRequest request, CancellationToken cancellationToken)
    {
        var reversalId = await sender.Send(new ReverseJournalEntryCommand(id, request.ReversalPostingDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = reversalId }, ApiResponse<Guid>.Ok(reversalId));
    }
}
