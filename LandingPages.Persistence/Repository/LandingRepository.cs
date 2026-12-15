using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class LandingRepository(ApplicationDbContext applicationDbContext) :
    Repository<Landing, Guid>(applicationDbContext), ILandingRepository
    {
    }
}
