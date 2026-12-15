using LandingPages.Domain.Entities;

namespace LandingPages.Domain.Interfaces
{
    public interface ILeadConsentRepository
    {
        string AddEntity(LeadConsent entity);
    }
}
