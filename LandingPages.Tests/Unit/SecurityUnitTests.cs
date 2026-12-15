using System.Security.Claims;
using System.Text;
using LandingPages.Contracts.Settings;
using LandingPages.Domain.Identities;
using LandingPages.Persistence;
using LandingPages.Persistence.Services.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LandingPages.Tests.Unit
{
    public class ApiKeyValidatorTests
    {
        private static readonly IConfiguration Config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [ApiKeyValidator.ConfigPath] = "clave-correcta" })
            .Build();

        private static HttpContext Request(string? apiKey)
        {
            var context = new DefaultHttpContext();
            if (apiKey is not null)
                context.Request.Headers[ApiKeyValidator.HeaderName] = apiKey;
            return context;
        }

        [Fact]
        public void Accepts_the_configured_key()
            => Assert.True(ApiKeyValidator.IsValid(Request("clave-correcta"), Config));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("clave-incorrecta")]
        [InlineData("CLAVE-CORRECTA")]
        [InlineData("clave-correcta ")]
        public void Rejects_missing_or_wrong_keys(string? apiKey)
            => Assert.False(ApiKeyValidator.IsValid(Request(apiKey), Config));

        [Fact]
        public void Rejects_everything_when_no_key_is_configured()
        {
            var empty = new ConfigurationBuilder().Build();
            Assert.False(ApiKeyValidator.IsValid(Request(""), empty));
            Assert.False(ApiKeyValidator.IsValid(Request("cualquiera"), empty));
        }
    }

    public class RefreshTokenTests
    {
        private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void New_user_has_no_valid_refresh_token()
            => Assert.False(new User { Tokens = [] }.IsValidRefreshToken("hash", Now));

        [Fact]
        public void Valid_until_expiry()
        {
            var user = new User { Tokens = [] };
            user.SetRefreshToken("hash-1", Now.AddMinutes(10));

            Assert.True(user.IsValidRefreshToken("hash-1", Now));
            Assert.False(user.IsValidRefreshToken("otro-hash", Now));
            Assert.False(user.IsValidRefreshToken("hash-1", Now.AddMinutes(10)));
        }

        [Fact]
        public void Setting_a_new_token_replaces_the_previous_one()
        {
            var user = new User { Tokens = [] };
            user.SetRefreshToken("hash-1", Now.AddMinutes(10));
            user.SetRefreshToken("hash-2", Now.AddMinutes(10));

            Assert.Single(user.Tokens);
            Assert.False(user.IsValidRefreshToken("hash-1", Now));
            Assert.True(user.IsValidRefreshToken("hash-2", Now));
        }
    }

    public class JwtParametersTests
    {
        private static readonly JwtSettings Settings = new()
        {
            Secret = "clave-de-pruebas-con-mas-de-32-caracteres!!",
            ValidIssuer = "LandingPagesApi",
            ValidAudience = "LandingPagesClient",
            TokenValidityInMinutes = 60,
            RefreshTokenValidityInMinutes = 120
        };

        private static string Token(string issuer, string audience, string secret, DateTime expires)
            => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = audience,
                Subject = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1")]),
                NotBefore = expires.AddHours(-2),
                Expires = expires,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256)
            });

        private static async Task<bool> IsValid(string token, bool validateLifetime = true)
            => (await new JsonWebTokenHandler().ValidateTokenAsync(token, JwtTokenParameters.Create(Settings, validateLifetime))).IsValid;

        [Fact]
        public async Task Accepts_token_signed_with_our_key()
            => Assert.True(await IsValid(Token(Settings.ValidIssuer!, Settings.ValidAudience!, Settings.Secret!, DateTime.UtcNow.AddMinutes(5))));

        [Fact]
        public async Task Rejects_wrong_issuer_audience_or_key()
        {
            var exp = DateTime.UtcNow.AddMinutes(5);
            Assert.False(await IsValid(Token("otro", Settings.ValidAudience!, Settings.Secret!, exp)));
            Assert.False(await IsValid(Token(Settings.ValidIssuer!, "otro", Settings.Secret!, exp)));
            Assert.False(await IsValid(Token(Settings.ValidIssuer!, Settings.ValidAudience!, "otra-clave-distinta-de-mas-de-32-caracteres", exp)));
        }

        [Fact]
        public async Task Expired_token_only_valid_when_lifetime_is_not_checked()
        {
            var expired = Token(Settings.ValidIssuer!, Settings.ValidAudience!, Settings.Secret!, DateTime.UtcNow.AddMinutes(-5));
            Assert.False(await IsValid(expired));
            Assert.True(await IsValid(expired, validateLifetime: false)); // así funciona el refresh
        }
    }
}
