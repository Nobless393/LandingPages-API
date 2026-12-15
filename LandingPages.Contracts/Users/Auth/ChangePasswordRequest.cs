namespace LandingPages.Contracts.Users.Auth
{
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
}
