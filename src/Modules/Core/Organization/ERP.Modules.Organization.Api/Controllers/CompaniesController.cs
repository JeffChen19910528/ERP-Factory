using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Api.Contracts;
using ERP.Modules.Organization.Application.Companies.Commands.ActivateCompany;
using ERP.Modules.Organization.Application.Companies.Commands.ArchiveCompany;
using ERP.Modules.Organization.Application.Companies.Commands.CreateCompany;
using ERP.Modules.Organization.Application.Companies.Commands.DeactivateCompany;
using ERP.Modules.Organization.Application.Companies.Commands.SubmitCompanyForApproval;
using ERP.Modules.Organization.Application.Companies.Commands.SuspendCompany;
using ERP.Modules.Organization.Application.Companies.Commands.UpdateCompany;
using ERP.Modules.Organization.Application.Companies.Dtos;
using ERP.Modules.Organization.Application.Companies.Queries.GetCompanyById;
using ERP.Modules.Organization.Application.Companies.Queries.SearchCompanies;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Organization.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Organization.Api.Controllers;

[Route("api/v1/core/companies")]
public sealed class CompaniesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CompanyDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCompaniesQuery(currentUser.TenantId, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyRead)]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCompanyByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCompanyRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCompanyCommand(
                request.Code, request.Name, request.BusinessNumber, request.TaxNumber,
                request.CurrencyId, request.LanguageId, request.CountryId, request.TimezoneId),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCompanyRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateCompanyCommand(id, request.Name, request.ShortName, request.EnglishName, request.LegalName), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/submit")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitCompanyForApprovalCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateCompanyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/suspend")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanySuspend)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Suspend(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SuspendCompanyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanySuspend)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateCompanyCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = OrganizationPermissions.OrganizationCompanyDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCompanyCommand(id), cancellationToken);
        return NoContent();
    }
}
