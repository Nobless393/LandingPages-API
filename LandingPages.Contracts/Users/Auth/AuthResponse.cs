using LandingPages.Contracts.Roles;

namespace LandingPages.Contracts.Users.Auth
{
    public sealed record AuthResponse(
        Guid UserId,
        string Name,
        string LastName,
        string UserName,
        string Email,
        string AccessToken,
        string RefreshToken,
        long ExpiresIn,
        List<RoleName> Roles,
        List<ModulePermission> Permissions);
}
