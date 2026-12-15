using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Product;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Products
{
    public class GetProductsQueryHandler : IQueryHandler<GetProductsQuery, List<ProductVm>>
    {
        private readonly IProductRepository _productRepository;

        public GetProductsQueryHandler(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<Result<List<ProductVm>>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
        {
            var products = await _productRepository
            .FindAllAsQueryable()
            .Select(response => new ProductVm(
                response.Id,
                response.Name
                ))
            .ToListAsync(cancellationToken);

            return Result.Success(products);
        }
    }
}
