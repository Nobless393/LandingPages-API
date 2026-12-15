namespace LandingPages.Contracts.Users.Auth
{
    public sealed record DomainRegisterRequest(
        string Names,
        string LastNames,
        string UserName,
        string Email,
        Guid RoleId);
}
