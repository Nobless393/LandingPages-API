using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class ProductRepository(ApplicationDbContext applicationDbContext) :
    Repository<Product, int>(applicationDbContext), IProductRepository
    {
    }
}
