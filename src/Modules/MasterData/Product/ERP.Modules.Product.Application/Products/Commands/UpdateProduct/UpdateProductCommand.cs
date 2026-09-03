using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(Guid ProductId, string Name, string? Description, Guid? CategoryId, Guid? UnitOfMeasureId)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "Update";
    public string? EntityId => ProductId.ToString();
}

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateProductCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateProductCommand>
{
    public async Task Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.Update(request.Name, request.Description, request.CategoryId, request.UnitOfMeasureId, currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
