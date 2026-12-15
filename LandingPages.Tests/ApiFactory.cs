using System.Data.Common;
using LandingPages.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LandingPages.Tests
{
    /// <summary>
    /// Levanta la API completa en memoria con una base SQLite temporal (no necesita SQL Server).
    /// </summary>
    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        public const string ApiKey = "test-api-key-1234567890";
        public const string AdminUser = "admin";
        public const string AdminPassword = "Admin-Test-Pass1!";

        private readonly DbConnection _connection = new SqliteConnection("DataSource=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();

            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=not-used");
            builder.UseSetting("JwtSettings:Secret", "clave-de-pruebas-con-mas-de-32-caracteres!!");
            builder.UseSetting("JwtSettings:ValidIssuer", "LandingPagesApi");
            builder.UseSetting("JwtSettings:ValidAudience", "LandingPagesClient");
            builder.UseSetting("JwtSettings:TokenValidityInMinutes", "60");
            builder.UseSetting("JwtSettings:RefreshTokenValidityInMinutes", "120");
            builder.UseSetting("ApiKeySettings:Secret", ApiKey);
            builder.UseSetting("SeedAdmin:UserName", AdminUser);
            builder.UseSetting("SeedAdmin:Password", AdminPassword);
            builder.UseSetting("RateLimiting:PublicFormsPerMinute", "10000");
            builder.UseSetting("Serilog:WriteTo:1:Name", "Console");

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
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _connection.Dispose();
        }
    }
}
