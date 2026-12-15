using LandingPages.Domain.Identities;

namespace LandingPages.Domain.Interfaces
{
    public interface IUserCampaignRepository
    {
        IQueryable<UserCampaign> FindAllAsQueryable();
    }
}
