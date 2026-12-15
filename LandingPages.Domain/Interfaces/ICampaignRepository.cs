using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface ICampaignRepository
    {
        IQueryable<Campaign> FindAllAsQueryable();
        IQueryable<Campaign> FindAsQueryable(Expression<Func<Campaign, bool>> predicate);
        string AddEntity(Campaign entity);
        void Update(Campaign entity);
        void Delete(Campaign entity);
    }
}
