using LandingPages.Domain.Common.Primitives;
using Microsoft.AspNetCore.Identity;

namespace LandingPages.Domain.Identities
{
    public class User : IdentityUser<Guid>, IEntity<Guid>
    {
        public string Names { get; set; }

        public string LastNames { get; set; }

        public bool IsActive { get; set; }

        public virtual ICollection<UserRole> UserRoles { get; set; }

        public virtual ICollection<UserLogin> Logins { get; set; }

        public virtual ICollection<UserToken> Tokens { get; set; }

        public ICollection<UserCampaign> UserCampaigns { get; set; }

        public string GetFullName() => $"{Names ?? string.Empty} {LastNames ?? string.Empty}";

        /// <summary>
        /// Comprueba el refresh token. En base de datos solo se guarda su hash SHA-256,
        /// nunca el valor original.
        /// </summary>
        public bool IsValidRefreshToken(string refreshTokenHash, DateTime utcNow)
        {
            var token = Tokens?.FirstOrDefault(t => t.Name == UserToken.RefreshTokenName);
            return token?.Token is not null
                && token.ExpiryTime is not null
                && token.Token == refreshTokenHash
                && utcNow < token.ExpiryTime.Value;
        }

        public void SetRefreshToken(string refreshTokenHash, DateTime expiryTimeUtc)
        {
            Tokens ??= new List<UserToken>();
            var token = Tokens.FirstOrDefault(t => t.Name == UserToken.RefreshTokenName);

            if (token is null)
                Tokens.Add(new UserToken(refreshTokenHash, expiryTimeUtc));
            else
            {
                token.Token = refreshTokenHash;
                token.ExpiryTime = expiryTimeUtc;
            }
        }

        private readonly List<DomainEvent> _domainEvents = new();

        public IReadOnlyCollection<DomainEvent> GetDomainEvents() => _domainEvents.ToList();

        public void Raise(DomainEvent domainEvent)
        {
            _domainEvents.Add(domainEvent);
        }

        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }
    }
}
