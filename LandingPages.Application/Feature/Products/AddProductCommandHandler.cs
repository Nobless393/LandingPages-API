using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Product;
using LandingPages.Contracts.Product.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Products
{
    public class AddProductCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork) : ICommandHandler<AddProductCommand, ProductVm>
    {
        public async Task<Result<ProductVm>> Handle(AddProductCommand request, CancellationToken cancellationToken)
        {
            var name = request.Request.Name.Trim();

            var exists = await productRepository
                .FindAsQueryable(p => p.Name.ToLower() == name.ToLower())
                .AnyAsync(cancellationToken);
            if (exists)
                return ProductErrors.ProductAlreadyExist;

            var product = new Product { Name = name };
            productRepository.AddEntity(product);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new ProductVm(product.Id, product.Name);
        }
    }
}
