using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierNote;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierNote;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetSupplierNoteById;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierNotes;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>Credit/Debit Notes adjusting an already-Approved Supplier Invoice (docs/specifications/usecases/
/// finance/AccountsPayable.md, Business Rule 7/8).</summary>
[Route("api/v1/finance/supplier-notes")]
public sealed class SupplierNotesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceSupplierNoteRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupplierNoteDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? supplierInvoiceId, [FromQuery] string? noteType,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchSupplierNotesQuery(currentUser.RequireCompanyId(), parameters, supplierInvoiceId, noteType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierNoteRead)]
    [ProducesResponseType(typeof(ApiResponse<SupplierNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSupplierNoteByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceSupplierNoteCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSupplierNoteRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateSupplierNoteCommand(
                request.NoteNumber, request.NoteType, request.SupplierInvoiceId, request.FiscalPeriodId, request.PostingDate,
                request.Description, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierNoteSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitSupplierNoteCommand(id), cancellationToken);
        return NoContent();
    }
}
