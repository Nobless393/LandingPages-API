namespace LandingPages.Contracts.Users.Auth
{
    public sealed record UpdateUserResponse(
        Guid UserId,
        Guid RoleId,
        string Email,
        string Name,
        string LastName,
        string UserName,
        List<int>? NewlyAssignedCampaigns);
}
