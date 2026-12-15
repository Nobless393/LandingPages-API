using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class CampaignRepository(ApplicationDbContext applicationDbContext) :
    Repository<Campaign, int>(applicationDbContext), ICampaignRepository
    {
    }
}
