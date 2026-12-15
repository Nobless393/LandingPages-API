using dotenv.net;

namespace LandingPages.Api.Extensions
{
    public static class AppSettingsConfiguration
    {
        /// <summary>
        /// Carga un archivo .env opcional como variables de entorno. Debe llamarse ANTES de
        /// WebApplication.CreateBuilder: así el orden de prioridad queda como en cualquier app .NET
        /// (appsettings.json &lt; appsettings.{Entorno}.json &lt; user-secrets &lt; variables de entorno).
        /// </summary>
        public static void LoadDotEnv()
        {
            DotEnv.Load(new DotEnvOptions(ignoreExceptions: true, probeForEnv: true, probeLevelsToSearch: 2));
        }
    }
}
