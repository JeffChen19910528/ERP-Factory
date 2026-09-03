using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierAggregate = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;
using SupplierType = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierType;
using SupplierCategory = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierCategory;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.CreateSupplier;

public sealed record CreateSupplierCommand(string Code, string Name, SupplierType Type, SupplierCategory Category)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSupplierCommandValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
    }
}

public sealed class CreateSupplierCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateSupplierCommand, Guid>
{
    public async Task<Guid> Handle(CreateSupplierCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Supplier.");

        if (await supplierRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("SUPPLIER_CODE_TAKEN", $"Supplier code '{request.Code}' already exists in this company.");
        }

        var supplier = SupplierAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.Name, request.Type, request.Category, currentUser.UserId);

        supplierRepository.Add(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return supplier.Id;
    }
}
