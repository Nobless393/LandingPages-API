using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Roles;

namespace LandingPages.Contracts.Users
{
    /// <param name="SessionExpiresAt">Caducidad del último refresh token emitido (null si nunca ha iniciado sesión).</param>
    public sealed record UserResponse(
            Guid UserId,
            string Name,
            string LastName,
            string UserName,
            string Email,
            DateTime? SessionExpiresAt,
            List<RoleName> Roles,
            bool IsActive,
            List<CampaignDto> Campaigns);
}
