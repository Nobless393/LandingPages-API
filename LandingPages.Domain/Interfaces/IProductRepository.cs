using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface IProductRepository
    {
        IQueryable<Product> FindAllAsQueryable();
        IQueryable<Product> FindAsQueryable(Expression<Func<Product, bool>> predicate);
        string AddEntity(Product entity);
    }
}
