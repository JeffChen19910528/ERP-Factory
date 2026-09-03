using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Commands.ArchiveProduct;

public sealed record ArchiveProductCommand(Guid ProductId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "Archive";
    public string? EntityId => ProductId.ToString();
}

public sealed class ArchiveProductCommandValidator : AbstractValidator<ArchiveProductCommand>
{
    public ArchiveProductCommandValidator() => RuleFor(x => x.ProductId).NotEmpty();
}

public sealed class ArchiveProductCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveProductCommand>
{
    public async Task Handle(ArchiveProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.Archive(currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
