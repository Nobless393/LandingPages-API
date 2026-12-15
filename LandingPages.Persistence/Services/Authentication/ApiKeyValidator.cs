using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace LandingPages.Persistence.Services.Authentication
{
    public static class ApiKeyValidator
    {
        public const string HeaderName = "X-Api-Key";
        public const string ConfigPath = "ApiKeySettings:Secret";

        public static bool IsValid(HttpContext http, IConfiguration configuration)
        {
            string? clientApiKey = http.Request.Headers[HeaderName].FirstOrDefault();
            string? secretApiKey = configuration[ConfigPath];

            if (string.IsNullOrWhiteSpace(clientApiKey) || string.IsNullOrWhiteSpace(secretApiKey))
                return false;

            // Comparación en tiempo constante para no filtrar información por tiempos de respuesta.
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(clientApiKey),
                Encoding.UTF8.GetBytes(secretApiKey));
        }
    }
}
