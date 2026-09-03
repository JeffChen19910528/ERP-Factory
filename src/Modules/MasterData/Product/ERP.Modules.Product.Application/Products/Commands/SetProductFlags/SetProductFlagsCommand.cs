using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Commands.SetProductFlags;

public sealed record SetProductFlagsCommand(Guid ProductId, bool IsSaleable, bool IsPurchasable) : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "SetFlags";
    public string? EntityId => ProductId.ToString();
}

public sealed class SetProductFlagsCommandValidator : AbstractValidator<SetProductFlagsCommand>
{
    public SetProductFlagsCommandValidator() => RuleFor(x => x.ProductId).NotEmpty();
}

public sealed class SetProductFlagsCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SetProductFlagsCommand>
{
    public async Task Handle(SetProductFlagsCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.SetSaleable(request.IsSaleable, currentUser.UserId);
        product.SetPurchasable(request.IsPurchasable, currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
