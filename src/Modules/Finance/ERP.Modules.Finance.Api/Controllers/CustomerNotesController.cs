using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerNote;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerNote;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerNoteById;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerNotes;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>Credit/Debit Notes adjusting an already-Approved Customer Invoice (docs/specifications/
/// usecases/finance/AccountsReceivable.md, Business Rule 7/8).</summary>
[Route("api/v1/finance/customer-notes")]
public sealed class CustomerNotesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceCustomerNoteRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CustomerNoteDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? customerInvoiceId, [FromQuery] string? noteType,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchCustomerNotesQuery(currentUser.RequireCompanyId(), parameters, customerInvoiceId, noteType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerNoteRead)]
    [ProducesResponseType(typeof(ApiResponse<CustomerNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerNoteByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceCustomerNoteCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCustomerNoteRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCustomerNoteCommand(
                request.NoteNumber, request.NoteType, request.CustomerInvoiceId, request.FiscalPeriodId, request.PostingDate,
                request.Description, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerNoteSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitCustomerNoteCommand(id), cancellationToken);
        return NoContent();
    }
}
