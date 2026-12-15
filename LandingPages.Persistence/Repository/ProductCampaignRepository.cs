using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using System.Linq.Expressions;

namespace LandingPages.Persistence.Repository
{
    public sealed class ProductCampaignRepository(ApplicationDbContext context) : IProductCampaignRepository
    {
        private readonly ApplicationDbContext _context = context;

        public IQueryable<ProductCampaigns> FindAllAsQueryable()
        {
            return _context.ProductCampaigns;
        }

        public IQueryable<ProductCampaigns> FindAsQueryable(Expression<Func<ProductCampaigns, bool>> predicate)
        {
            return _context.ProductCampaigns.Where(predicate);
        }

        public void AddEntity(ProductCampaigns entity)
        {
            _context.ProductCampaigns.Add(entity);
        }

        public void Update(ProductCampaigns entity)
        {
            _context.ProductCampaigns.Update(entity);
        }

        public void Delete(ProductCampaigns entity)
        {
            _context.ProductCampaigns.Remove(entity);
        }
    }
}
