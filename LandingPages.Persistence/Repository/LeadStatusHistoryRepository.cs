using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class LeadStatusHistoryRepository(ApplicationDbContext applicationDbContext) :
        Repository<LeadStatusHistory, int>(applicationDbContext), ILeadStatusHistoryRepository
    {
    }
}
