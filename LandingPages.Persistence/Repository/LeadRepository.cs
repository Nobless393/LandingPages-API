using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class LeadRepository(ApplicationDbContext applicationDbContext) :
    Repository<Lead, Guid>(applicationDbContext), ILeadRepository
    {
    }
}
