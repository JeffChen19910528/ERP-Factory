using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Commands.CreateDepartment;

public sealed record CreateDepartmentCommand(Guid CompanyId, string Code, string Name, Guid? ParentDepartmentId)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Department";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class CreateDepartmentCommandHandler(
    IDepartmentRepository departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateDepartmentCommand, Guid>
{
    public async Task<Guid> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        if (await departmentRepository.CodeExistsAsync(request.CompanyId, request.Code, cancellationToken))
        {
            throw new DomainException("DEPARTMENT_CODE_TAKEN", $"Department code '{request.Code}' already exists in this company.");
        }

        if (request.ParentDepartmentId is { } parentId)
        {
            _ = await departmentRepository.GetByIdAsync(parentId, cancellationToken)
                ?? throw new EntityNotFoundException("Department", parentId);
        }

        var department = Department.Create(
            currentUser.TenantId, request.CompanyId, request.Code, request.Name, request.ParentDepartmentId, currentUser.UserId);

        departmentRepository.Add(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return department.Id;
    }
}
