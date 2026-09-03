using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.ReparentDepartment;

public sealed record ReparentDepartmentCommand(Guid DepartmentId, Guid? NewParentDepartmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Reparent";
    public string? EntityId => DepartmentId.ToString();
}

public sealed class ReparentDepartmentCommandValidator : AbstractValidator<ReparentDepartmentCommand>
{
    public ReparentDepartmentCommandValidator() => RuleFor(x => x.DepartmentId).NotEmpty();
}

public sealed class ReparentDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReparentDepartmentCommand>
{
    public async Task Handle(ReparentDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        if (request.NewParentDepartmentId is { } parentId)
        {
            _ = await departmentRepository.GetByIdAsync(parentId, cancellationToken)
                ?? throw new EntityNotFoundException("Department", parentId);
        }

        department.Reparent(request.NewParentDepartmentId, currentUser.UserId);
        departmentRepository.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
