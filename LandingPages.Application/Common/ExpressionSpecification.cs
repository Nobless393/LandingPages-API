using LandingPages.Application.Interfaces;
using System.Linq.Expressions;

namespace LandingPages.Application.Common
{
    public abstract class ExpressionSpecification<TEntity> : ISpecification<TEntity> where TEntity : class
    {
        public Expression<Func<TEntity, bool>> Expression { get; private set; }

        private Func<TEntity, bool>? _expressionFunc;
        private Func<TEntity, bool> ExpressionFunc => _expressionFunc ??= Expression.Compile();

        protected ExpressionSpecification(Expression<Func<TEntity, bool>> expression)
        {
            Expression = expression;
        }

        public void AndAlso(Expression<Func<TEntity, bool>> additionalExpression)
        {
            var parameter = System.Linq.Expressions.Expression.Parameter(typeof(TEntity), "r");

            var currentBody = System.Linq.Expressions.Expression.Invoke(Expression, parameter);
            var additionalBody = System.Linq.Expressions.Expression.Invoke(additionalExpression, parameter);

            Expression = System.Linq.Expressions.Expression.Lambda<Func<TEntity, bool>>(
                System.Linq.Expressions.Expression.AndAlso(currentBody, additionalBody), parameter);
        }

        public bool IsSatisfiedBy(TEntity entity)
        {
            return ExpressionFunc(entity);
        }
    }
}
