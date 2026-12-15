using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface ILeadRepository
    {
        IQueryable<Lead> FindAllAsQueryable();
        IQueryable<Lead> FindAsQueryable(Expression<Func<Lead, bool>> predicate);
        string AddEntity(Lead entity);
        void Update(Lead entity);
    }
}
