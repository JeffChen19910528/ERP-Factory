using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Organization.Api.Contracts;
using ERP.Modules.Organization.Application.Departments.Commands.ActivateDepartment;
using ERP.Modules.Organization.Application.Departments.Commands.ArchiveDepartment;
using ERP.Modules.Organization.Application.Departments.Commands.CreateDepartment;
using ERP.Modules.Organization.Application.Departments.Commands.DeactivateDepartment;
using ERP.Modules.Organization.Application.Departments.Commands.ReparentDepartment;
using ERP.Modules.Organization.Application.Departments.Commands.UpdateDepartment;
using ERP.Modules.Organization.Application.Departments.Dtos;
using ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentById;
using ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentsByCompany;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Organization.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Organization.Api.Controllers;

[Route("api/v1/core/departments")]
public sealed class DepartmentsController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<DepartmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByCompany([FromQuery] Guid companyId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepartmentsByCompanyQuery(companyId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentRead)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepartmentByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateDepartmentCommand(request.CompanyId, request.Code, request.Name, request.ParentDepartmentId),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateDepartmentCommand(id, request.Name, request.ManagerId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/reparent")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reparent(Guid id, ReparentDepartmentRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReparentDepartmentCommand(id, request.NewParentDepartmentId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateDepartmentCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateDepartmentCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = OrganizationPermissions.OrganizationDepartmentDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveDepartmentCommand(id), cancellationToken);
        return NoContent();
    }
}
