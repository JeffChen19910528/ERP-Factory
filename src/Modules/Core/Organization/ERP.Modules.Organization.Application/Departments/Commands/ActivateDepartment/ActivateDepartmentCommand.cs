using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.ActivateDepartment;

public sealed record ActivateDepartmentCommand(Guid DepartmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Activate";
    public string? EntityId => DepartmentId.ToString();
}

public sealed class ActivateDepartmentCommandValidator : AbstractValidator<ActivateDepartmentCommand>
{
    public ActivateDepartmentCommandValidator() => RuleFor(x => x.DepartmentId).NotEmpty();
}

public sealed class ActivateDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateDepartmentCommand>
{
    public async Task Handle(ActivateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        department.Activate(currentUser.UserId);
        departmentRepository.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
