using Ardalis.Specification.EntityFrameworkCore;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Domain.Common.Primitives;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace LandingPages.Persistence.Repository
{
    public class Repository<TEntity, TKey>(
        ApplicationDbContext context) : IRepository<TEntity, TKey>
        where TEntity : BaseEntity<TKey>
        where TKey : IEquatable<TKey>
    {
        protected readonly ApplicationDbContext _context = context;
        private readonly List<Expression<Func<TEntity, object>>> _includeExpressions = new();
        private readonly List<string> _includeStrings = new();
        private readonly bool _enableTracking;

        public string AddEntity(TEntity entity)
        {
            return _context.Set<TEntity>().Add(entity).Entity.Id.ToString()!;
        }

        public void Add(TEntity entity)
        {
            _context.Set<TEntity>().Add(entity);
        }

        public void AddAsync(TEntity entity)
        {
            _context.Set<TEntity>().AddAsync(entity);
        }

        public void AddRange(List<TEntity> entities)
        {
            _context.Set<TEntity>().AddRange(entities);
        }

        public void Update(TEntity entity)
        {
            _context.Set<TEntity>().Update(entity);
        }

        public void Delete(TEntity entity)
        {
            _context.Set<TEntity>().Remove(entity);
        }

        public async Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await ConfigureQuery(predicate).FirstOrDefaultAsync(predicate, cancellationToken);
        }

        public async Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var query = ConfigureQuery(null);
            return await query.ToListAsync(cancellationToken);
        }

        public async Task<List<TEntity>> GetAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        {
            return await ConfigureQuery(predicate).ToListAsync(cancellationToken);
        }

        public IQueryable<TEntity> FindAllAsQueryable()
        {
            return ConfigureQuery(null);
        }

        public IQueryable<TEntity> FindAsQueryable(ExpressionSpecification<TEntity> specification)
        {
            return ConfigureQuery(specification.Expression);
        }

        public IQueryable<TEntity> FindAsQueryable(Expression<Func<TEntity, bool>> predicate)
        {
            return ConfigureQuery(predicate);
        }

        public IRepository<TEntity, TKey> Include(Expression<Func<TEntity, object>> includeExpression)
        {
            _includeExpressions.Add(includeExpression);
            return this;
        }

        public IRepository<TEntity, TKey> Include(string includeString)
        {
            _includeStrings.Add(includeString);
            return this;
        }

        public IRepository<TEntity, TKey> ThenInclude<TProperty, TNextProperty>(
            Expression<Func<TProperty, TNextProperty>> thenIncludeExpression)
        {
            return this;
        }

        public async Task<TEntity?> FindBySpecAsync(Ardalis.Specification.ISpecification<TEntity> specification, CancellationToken cancellationToken = default)
        {
            return await ApplySpecification(specification).FirstOrDefaultAsync(cancellationToken);
        }

        private IQueryable<TEntity> ApplySpecification(Ardalis.Specification.ISpecification<TEntity> specification)
        {
            var evaluator = new SpecificationEvaluator();
            return evaluator.GetQuery(_context.Set<TEntity>().AsQueryable(), specification);
        }

        private IQueryable<TEntity> ConfigureQuery(Expression<Func<TEntity, bool>>? predicate)
        {
            var query = _context.Set<TEntity>().AsQueryable();
            if (_enableTracking) query = query.AsNoTracking();
            query = _includeExpressions.Aggregate(query, (current, include) => current.Include(include));
            query = _includeStrings.Aggregate(query, (current, include) => current.Include(include));
            if (predicate != null) query = query.Where(predicate);
            return query;
        }
    }
}
