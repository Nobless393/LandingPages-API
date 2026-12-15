using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class LeadConsentRepository(ApplicationDbContext applicationDbContext) :
    Repository<LeadConsent, Guid>(applicationDbContext), ILeadConsentRepository
    {
    }
}
