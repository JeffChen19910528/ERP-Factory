using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Product.Application.Products.Dtos;
using ERP.Modules.Product.Application.Products.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Application.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;

public sealed class GetProductByIdQueryHandler(ProductRepository productRepository)
    : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new EntityNotFoundException("Product", request.ProductId);

        return product.ToDto();
    }
}
