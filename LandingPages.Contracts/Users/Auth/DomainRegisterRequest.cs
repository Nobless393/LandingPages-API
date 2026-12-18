namespace LandingPages.Contracts.Users.Auth
{
    public sealed record DomainRegisterRequest(
        string Names,
        string LastNames,
        string UserName,
        string Email,
        Guid RoleId,
        // Opcional: campañas del usuario, para crearlo con ellas en una sola llamada.
        List<int>? CampaignIds = null);
}
