using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.UpdateDepartment;

public sealed record UpdateDepartmentCommand(Guid DepartmentId, string Name, Guid? ManagerId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Update";
    public string? EntityId => DepartmentId.ToString();
}

public sealed class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateDepartmentCommand>
{
    public async Task Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        department.Update(request.Name, request.ManagerId, currentUser.UserId);
        departmentRepository.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
