using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Supplier.Api.Contracts;
using ERP.Modules.Supplier.Application.Suppliers.Commands.ActivateSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.AddSupplierAddress;
using ERP.Modules.Supplier.Application.Suppliers.Commands.AddSupplierContact;
using ERP.Modules.Supplier.Application.Suppliers.Commands.ArchiveSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.BlockSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.ChangePaymentTerm;
using ERP.Modules.Supplier.Application.Suppliers.Commands.ChangeRating;
using ERP.Modules.Supplier.Application.Suppliers.Commands.CreateSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.DeactivateSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.SetSupplierPreferences;
using ERP.Modules.Supplier.Application.Suppliers.Commands.UnblockSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Commands.UpdateSupplier;
using ERP.Modules.Supplier.Application.Suppliers.Dtos;
using ERP.Modules.Supplier.Application.Suppliers.Queries.GetSupplierById;
using ERP.Modules.Supplier.Application.Suppliers.Queries.SearchSuppliers;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Supplier.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Supplier.Api.Controllers;

[Route("api/v1/master/suppliers")]
public sealed class SuppliersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SupplierPermissions.SupplierRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupplierDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchSuppliersQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SupplierPermissions.SupplierRead)]
    [ProducesResponseType(typeof(ApiResponse<SupplierDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSupplierByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SupplierPermissions.SupplierCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSupplierCommand(request.Code, request.Name, request.Type, request.Category), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateSupplierCommand(id, request.Name, request.ShortName, request.TaxNumber, request.BusinessNumber), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/preferences")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetPreferences(Guid id, SetSupplierPreferencesRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetSupplierPreferencesCommand(id, request.CurrencyId, request.TaxProfileId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateSupplierCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/block")]
    [Authorize(Policy = SupplierPermissions.SupplierBlock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Block(Guid id, BlockSupplierRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new BlockSupplierCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/unblock")]
    [Authorize(Policy = SupplierPermissions.SupplierBlock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unblock(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnblockSupplierCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateSupplierCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = SupplierPermissions.SupplierDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveSupplierCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/payment-term")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePaymentTerm(Guid id, ChangePaymentTermRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangePaymentTermCommand(id, request.PaymentTermDays), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/rating")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeRating(Guid id, ChangeRatingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeRatingCommand(id, request.NewRating), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/addresses")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddAddress(Guid id, AddSupplierAddressRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new AddSupplierAddressCommand(id, request.Type, request.Line1, request.Line2, request.City, request.State, request.PostalCode, request.CountryCode, request.IsPrimary),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/contacts")]
    [Authorize(Policy = SupplierPermissions.SupplierUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddContact(Guid id, AddSupplierContactRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddSupplierContactCommand(id, request.Name, request.Title, request.Email, request.Phone, request.IsPrimary), cancellationToken);
        return NoContent();
    }
}
