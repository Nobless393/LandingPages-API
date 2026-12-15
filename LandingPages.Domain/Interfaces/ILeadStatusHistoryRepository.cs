using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface ILeadStatusHistoryRepository
    {
        IQueryable<LeadStatusHistory> FindAsQueryable(Expression<Func<LeadStatusHistory, bool>> predicate);
        string AddEntity(LeadStatusHistory entity);
    }
}
