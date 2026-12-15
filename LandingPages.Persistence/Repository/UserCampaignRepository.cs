using LandingPages.Domain.Identities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class UserCampaignRepository(ApplicationDbContext context)
        : IUserCampaignRepository
    {
        private readonly ApplicationDbContext _context = context;

        public IQueryable<UserCampaign> FindAllAsQueryable()
        {
            return _context.UserCampaign;
        }
    }
}
