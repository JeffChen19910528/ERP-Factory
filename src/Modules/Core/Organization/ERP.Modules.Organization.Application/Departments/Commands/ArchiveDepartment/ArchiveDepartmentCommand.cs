using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.ArchiveDepartment;

public sealed record ArchiveDepartmentCommand(Guid DepartmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Archive";
    public string? EntityId => DepartmentId.ToString();
}

public sealed class ArchiveDepartmentCommandValidator : AbstractValidator<ArchiveDepartmentCommand>
{
    public ArchiveDepartmentCommandValidator() => RuleFor(x => x.DepartmentId).NotEmpty();
}

public sealed class ArchiveDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveDepartmentCommand>
{
    public async Task Handle(ArchiveDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        department.Archive(currentUser.UserId);
        departmentRepository.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
