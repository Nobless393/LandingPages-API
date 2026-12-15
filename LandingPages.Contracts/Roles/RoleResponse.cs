namespace LandingPages.Contracts.Roles
{
    public sealed record RoleResponse(
        Guid RoleId,
        string NormalizedName);
}
