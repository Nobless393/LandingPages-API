namespace LandingPages.Contracts.Users.Auth
{
    public sealed record RefreshTokenRequest(string AccessToken, string RefreshToken);
}
