using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface ILandingRepository
    {
        IQueryable<Landing> FindAllAsQueryable();
        IQueryable<Landing> FindAsQueryable(Expression<Func<Landing, bool>> predicate);
        string AddEntity(Landing entity);
        void Add(Landing entity);
        void Update(Landing entity);
        void Delete(Landing entity);
    }
}
