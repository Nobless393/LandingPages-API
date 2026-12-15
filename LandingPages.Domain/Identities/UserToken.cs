using Microsoft.AspNetCore.Identity;

namespace LandingPages.Domain.Identities
{
    public class UserToken : IdentityUserToken<Guid>
    {
        public const string RefreshTokenName = "refresh";

        public string? Token { get; set; }

        public DateTime? ExpiryTime { get; set; }

        public virtual User User { get; set; }

        public UserToken(string? refreshToken, DateTime? expirationDate)
        {
            LoginProvider = "system";
            Name = RefreshTokenName;
            Token = refreshToken;
            ExpiryTime = expirationDate;
        }

        public UserToken()
        {
        }
    }
}
