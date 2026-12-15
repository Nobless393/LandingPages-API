using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Product;

namespace LandingPages.Application.Feature.Products
{
    public sealed record GetProductByIdQuery(int ProductId) : IQuery<ProductVm>;
}
