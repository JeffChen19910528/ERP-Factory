using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Customer.Api.Contracts;
using ERP.Modules.Customer.Application.Customers.Commands.ActivateCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.AddCustomerAddress;
using ERP.Modules.Customer.Application.Customers.Commands.AddCustomerContact;
using ERP.Modules.Customer.Application.Customers.Commands.ArchiveCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.BlockCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.ChangeCreditLimit;
using ERP.Modules.Customer.Application.Customers.Commands.ChangeCreditRating;
using ERP.Modules.Customer.Application.Customers.Commands.CreateCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.DeactivateCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.SetCustomerPreferences;
using ERP.Modules.Customer.Application.Customers.Commands.UnblockCustomer;
using ERP.Modules.Customer.Application.Customers.Commands.UpdateCustomer;
using ERP.Modules.Customer.Application.Customers.Dtos;
using ERP.Modules.Customer.Application.Customers.Queries.GetCustomerById;
using ERP.Modules.Customer.Application.Customers.Queries.SearchCustomers;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Customer.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Customer.Api.Controllers;

[Route("api/v1/master/customers")]
public sealed class CustomersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = CustomerPermissions.CustomerRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CustomerDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCustomersQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = CustomerPermissions.CustomerRead)]
    [ProducesResponseType(typeof(ApiResponse<CustomerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = CustomerPermissions.CustomerCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateCustomerCommand(request.Code, request.Name, request.Type, request.Category), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateCustomerCommand(id, request.Name, request.ShortName, request.TaxNumber, request.BusinessNumber), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/preferences")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetPreferences(Guid id, SetCustomerPreferencesRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetCustomerPreferencesCommand(id, request.CurrencyId, request.WarehouseId, request.TaxProfileId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCustomerCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/block")]
    [Authorize(Policy = CustomerPermissions.CustomerBlock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Block(Guid id, BlockCustomerRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new BlockCustomerCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/unblock")]
    [Authorize(Policy = CustomerPermissions.CustomerBlock)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unblock(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnblockCustomerCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCustomerCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = CustomerPermissions.CustomerDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCustomerCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/credit-limit")]
    [Authorize(Policy = CustomerPermissions.CustomerChangeCreditLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeCreditLimit(Guid id, ChangeCreditLimitRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeCreditLimitCommand(id, request.NewCreditLimit), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/credit-rating")]
    [Authorize(Policy = CustomerPermissions.CustomerChangeCreditLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeCreditRating(Guid id, ChangeCreditRatingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeCreditRatingCommand(id, request.NewRating), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/addresses")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddAddress(Guid id, AddCustomerAddressRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new AddCustomerAddressCommand(id, request.Type, request.Line1, request.Line2, request.City, request.State, request.PostalCode, request.CountryCode, request.IsPrimary),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/contacts")]
    [Authorize(Policy = CustomerPermissions.CustomerUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddContact(Guid id, AddCustomerContactRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddCustomerContactCommand(id, request.Name, request.Title, request.Email, request.Phone, request.IsPrimary), cancellationToken);
        return NoContent();
    }
}
