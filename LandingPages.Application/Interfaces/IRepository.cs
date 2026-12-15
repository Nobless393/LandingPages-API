using LandingPages.Application.Common;
using LandingPages.Domain.Common.Primitives;
using System.Linq.Expressions;

namespace LandingPages.Application.Interfaces
{
    public interface IRepository<TEntity, TKey>
        where TEntity : BaseEntity<TKey>
        where TKey : IEquatable<TKey>
    {
        string AddEntity(TEntity entity);
        void Add(TEntity entity);
        void AddAsync(TEntity entity);
        void AddRange(List<TEntity> entities);
        void Update(TEntity entity);
        void Delete(TEntity entity);
        Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
        Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<List<TEntity>> GetAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
        IQueryable<TEntity> FindAllAsQueryable();
        IQueryable<TEntity> FindAsQueryable(ExpressionSpecification<TEntity> specification);
        IQueryable<TEntity> FindAsQueryable(Expression<Func<TEntity, bool>> predicate);
        IRepository<TEntity, TKey> Include(Expression<Func<TEntity, object>> includeExpression);
        IRepository<TEntity, TKey> Include(string includeString);
        IRepository<TEntity, TKey> ThenInclude<TProperty, TNextProperty>(
            Expression<Func<TProperty, TNextProperty>> thenIncludeExpression);
        Task<TEntity?> FindBySpecAsync(
            Ardalis.Specification.ISpecification<TEntity> specification, CancellationToken cancellationToken = default);
    }
}
