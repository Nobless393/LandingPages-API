using LandingPages.Domain.Entities;

namespace LandingPages.Domain.Identities
{
    public class UserCampaign
    {
        public int CampaignId { get; set; }
        public Guid UserId { get; set; }

        public Campaign Campaign { get; set; }
        public User User { get; set; }
    }
}
