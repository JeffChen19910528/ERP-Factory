using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Commands.ChangeStandardCost;

public sealed record ChangeStandardCostCommand(Guid ProductId, decimal NewStandardCost) : ICommand, IAuditableCommand
{
    public string ModuleName => "Product";
    public string EntityName => "Product";
    public string Action => "ChangeStandardCost";
    public string? EntityId => ProductId.ToString();
}

public sealed class ChangeStandardCostCommandValidator : AbstractValidator<ChangeStandardCostCommand>
{
    public ChangeStandardCostCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.NewStandardCost).GreaterThanOrEqualTo(0);
    }
}

public sealed class ChangeStandardCostCommandHandler(
    ProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangeStandardCostCommand>
{
    public async Task Handle(ChangeStandardCostCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        product.ChangeStandardCost(request.NewStandardCost, currentUser.UserId);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
