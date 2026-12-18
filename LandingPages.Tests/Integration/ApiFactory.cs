using System.Data.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LandingPages.Tests
{
    /// <summary>
    /// Levanta la API completa en memoria con una base SQLite temporal (no necesita SQL Server).
    /// Cada clase de tests recibe su propia instancia, y por tanto su propia base de datos.
    /// </summary>
    public class ApiFactory : WebApplicationFactory<Program>
    {
        public const string ApiKey = "test-api-key-1234567890";
        public const string AdminUser = "admin";
        public const string AdminPassword = "Admin-Test-Pass1!";

        private readonly DbConnection _connection = new SqliteConnection("DataSource=:memory:");

        public FakeEmailSender Emails { get; } = new();

        protected virtual string EnvironmentName => "Testing";

        protected virtual int PublicFormsPerMinute => 100_000;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();

            builder.UseEnvironment(EnvironmentName);
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=not-used");
            builder.UseSetting("JwtSettings:Secret", "clave-de-pruebas-con-mas-de-32-caracteres!!");
            builder.UseSetting("JwtSettings:ValidIssuer", "LandingPagesApi");
            builder.UseSetting("JwtSettings:ValidAudience", "LandingPagesClient");
            builder.UseSetting("JwtSettings:TokenValidityInMinutes", "60");
            builder.UseSetting("JwtSettings:RefreshTokenValidityInMinutes", "120");
            builder.UseSetting("ApiKeySettings:Secret", ApiKey);
            builder.UseSetting("SeedAdmin:UserName", AdminUser);
            builder.UseSetting("SeedAdmin:Password", AdminPassword);
            builder.UseSetting("RateLimiting:PublicFormsPerMinute", PublicFormsPerMinute.ToString());
            builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");

            builder.ConfigureServices(services =>
            {
                var descriptors = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                             || d.ServiceType == typeof(DbContextOptions)
                             || d.ServiceType.Name.Contains("DbContextOptionsConfiguration"))
                    .ToList();
                foreach (var descriptor in descriptors)
                    services.Remove(descriptor);

                services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));

                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(Emails);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _connection.Dispose();
        }
    }

    /// <summary>Igual que ApiFactory pero con un límite de peticiones muy bajo.</summary>
    public sealed class LowRateLimitApiFactory : ApiFactory
    {
        protected override int PublicFormsPerMinute => 3;
    }

    /// <summary>API en entorno Development (Swagger activo).</summary>
    public sealed class DevelopmentApiFactory : ApiFactory
    {
        protected override string EnvironmentName => "Development";
    }
}

namespace LandingPages.Tests
{
    /// <summary>API con los datos de ejemplo activados (DemoData:Enabled = true).</summary>
    public sealed class DemoDataApiFactory : ApiFactory
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("DemoData:Enabled", "true");
        }
    }
}
