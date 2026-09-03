using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Commands.ActivateProduct;

public sealed record ActivateProductCommand(Guid ProductId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "Activate";
    public string? EntityId => ProductId.ToString();
}

public sealed class ActivateProductCommandValidator : AbstractValidator<ActivateProductCommand>
{
    public ActivateProductCommandValidator() => RuleFor(x => x.ProductId).NotEmpty();
}

public sealed class ActivateProductCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateProductCommand>
{
    public async Task Handle(ActivateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.Activate(currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
