using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Product;
using LandingPages.Contracts.Product.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Products
{
    public class GetProductByIdQueryHandler : IQueryHandler<GetProductByIdQuery, ProductVm>
    {
        private readonly IProductRepository _productRepository;

        public GetProductByIdQueryHandler(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<Result<ProductVm>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
        {
            var product = await _productRepository
                .FindAsQueryable(src => src.Id == request.ProductId)
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == request.ProductId, cancellationToken);

            if (product is null)
                return ProductErrors.ProductNotFound;

            return Result.Success(new ProductVm(
                product.Id,
                product.Name
            ));
        }
    }
}
