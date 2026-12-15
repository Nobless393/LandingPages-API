using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Persistence.Repository
{
    public sealed class CookieRepository(ApplicationDbContext applicationDbContext) :
    Repository<Cookie, Guid>(applicationDbContext), ICookieRepository
    {
    }
}
