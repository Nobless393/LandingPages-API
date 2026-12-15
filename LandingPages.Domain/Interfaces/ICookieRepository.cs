using LandingPages.Domain.Entities;

namespace LandingPages.Domain.Interfaces
{
    public interface ICookieRepository
    {
        string AddEntity(Cookie entity);
    }
}
