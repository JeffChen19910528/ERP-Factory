using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;
using ProductAlternateCodeType = global::ERP.Modules.Product.Domain.Products.ProductAlternateCodeType;

namespace ERP.Modules.Product.Application.Products.Commands.AddProductAlternateCode;

public sealed record AddProductAlternateCodeCommand(Guid ProductId, ProductAlternateCodeType Type, string Value) : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "AddAlternateCode";
    public string? EntityId => ProductId.ToString();
}

public sealed class AddProductAlternateCodeCommandValidator : AbstractValidator<AddProductAlternateCodeCommand>
{
    public AddProductAlternateCodeCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Value).NotEmpty().MaximumLength(100);
    }
}

public sealed class AddProductAlternateCodeCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddProductAlternateCodeCommand>
{
    public async Task Handle(AddProductAlternateCodeCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.AddAlternateCode(request.Type, request.Value, currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
