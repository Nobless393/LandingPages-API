using System.ComponentModel.DataAnnotations;

namespace LandingPages.Contracts.Settings
{
    public class JwtSettings
    {
        public const string SectionName = "JwtSettings";

        [Required, MinLength(32)]
        public string? Secret { get; set; }

        [Required]
        public string? ValidIssuer { get; set; }

        [Required]
        public string? ValidAudience { get; set; }

        [Required, Range(1, 1440)]
        public int? TokenValidityInMinutes { get; set; }

        [Required, Range(1, 43200)]
        public int? RefreshTokenValidityInMinutes { get; set; }
    }
}
