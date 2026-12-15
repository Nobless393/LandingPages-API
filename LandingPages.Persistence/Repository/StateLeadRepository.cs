using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class StateLeadRepository(ApplicationDbContext applicationDbContext) :
    Repository<ManagementLead, int>(applicationDbContext), IStateLeadRepository
    {
    }
}
