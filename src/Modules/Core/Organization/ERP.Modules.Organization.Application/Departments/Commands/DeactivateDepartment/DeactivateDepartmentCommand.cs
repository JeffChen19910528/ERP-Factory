using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.DeactivateDepartment;

public sealed record DeactivateDepartmentCommand(Guid DepartmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Deactivate";
    public string? EntityId => DepartmentId.ToString();
}

public sealed class DeactivateDepartmentCommandValidator : AbstractValidator<DeactivateDepartmentCommand>
{
    public DeactivateDepartmentCommandValidator() => RuleFor(x => x.DepartmentId).NotEmpty();
}

public sealed class DeactivateDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateDepartmentCommand>
{
    public async Task Handle(DeactivateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        department.Deactivate(currentUser.UserId);
        departmentRepository.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
