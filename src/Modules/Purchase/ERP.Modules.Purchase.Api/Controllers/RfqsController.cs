using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.Rfqs.Commands.CancelRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.CloseRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.CreateRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.InviteRfqSupplier;
using ERP.Modules.Purchase.Application.Rfqs.Commands.RemoveRfqSupplier;
using ERP.Modules.Purchase.Application.Rfqs.Commands.ReviseRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.SendRfq;
using ERP.Modules.Purchase.Application.Rfqs.Dtos;
using ERP.Modules.Purchase.Application.Rfqs.Queries.GetRfqById;
using ERP.Modules.Purchase.Application.Rfqs.Queries.SearchRfqs;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// RFQ status transitions are direct, permission-gated commands, not Workflow-module approval integration -
/// unlike Purchase Request's Submit, sending/closing/cancelling/revising an RFQ is the Purchase Officer's
/// own unilateral procurement action (see docs/specifications/usecases/purchase/RFQ.md's "Workflow" section).
/// </summary>
[Route("api/v1/purchase/rfqs")]
public sealed class RfqsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RfqDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchRfqsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqRead)]
    [ProducesResponseType(typeof(ApiResponse<RfqDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRfqByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRfqRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateRfqCommand(request.PurchaseRequestIds, request.ExpirationDate, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/suppliers")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqInvite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> InviteSupplier(Guid id, InviteRfqSupplierRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new InviteRfqSupplierCommand(id, request.SupplierId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/suppliers/{supplierId:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqInvite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveSupplier(Guid id, Guid supplierId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveRfqSupplierCommand(id, supplierId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/send")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqSend)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Send(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SendRfqCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqClose)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseRfqCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelRfqCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revise")]
    [Authorize(Policy = PurchasePermissions.PurchaseRfqRevise)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Revise(Guid id, ReviseRfqRequest request, CancellationToken cancellationToken)
    {
        var newId = await sender.Send(new ReviseRfqCommand(id, request.NewExpirationDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newId }, ApiResponse<Guid>.Ok(newId));
    }
}
