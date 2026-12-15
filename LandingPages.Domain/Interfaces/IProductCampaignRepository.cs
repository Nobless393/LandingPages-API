using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface IProductCampaignRepository
    {
        IQueryable<ProductCampaigns> FindAllAsQueryable();
        IQueryable<ProductCampaigns> FindAsQueryable(Expression<Func<ProductCampaigns, bool>> predicate);
        void AddEntity(ProductCampaigns entity);
        void Update(ProductCampaigns entity);
        void Delete(ProductCampaigns entity);
    }
}
