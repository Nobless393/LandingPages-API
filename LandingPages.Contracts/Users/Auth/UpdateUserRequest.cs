namespace LandingPages.Contracts.Users.Auth
{
    public sealed record UpdateUserRequest(
        Guid UserId,
        Guid RoleId,
        string Email,
        string Name,
        string LastName,
        string UserName,
        bool IsActive,
        List<int>? CampaignIds);
}
