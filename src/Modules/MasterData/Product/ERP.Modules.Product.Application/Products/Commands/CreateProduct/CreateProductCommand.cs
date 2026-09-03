using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductAggregate = global::ERP.Modules.Product.Domain.Products.Product;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;
using ProductType = global::ERP.Modules.Product.Domain.Products.ProductType;

namespace ERP.Modules.Product.Application.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(string Code, string Name, ProductType Type) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class CreateProductCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateProductCommand, Guid>
{
    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Product.");

        if (await productRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("PRODUCT_CODE_TAKEN", $"Product code '{request.Code}' already exists in this company.");
        }

        var product = ProductAggregate.Create(currentUser.TenantId, companyId, request.Code, request.Name, request.Type, currentUser.UserId);

        productRepository.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}
