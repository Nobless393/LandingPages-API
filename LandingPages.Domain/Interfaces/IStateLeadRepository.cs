using LandingPages.Domain.Entities;
using System.Linq.Expressions;

namespace LandingPages.Domain.Interfaces
{
    public interface IStateLeadRepository
    {
        IQueryable<ManagementLead> FindAllAsQueryable();
        IQueryable<ManagementLead> FindAsQueryable(Expression<Func<ManagementLead, bool>> predicate);
    }
}
