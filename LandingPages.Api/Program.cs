using LandingPages.Api.Extensions;
using LandingPages.Persistence;

AppSettingsConfiguration.LoadDotEnv();

var builder = WebApplication.CreateBuilder(args);

var app = builder.ConfigureServices()
                 .ConfigurePipeline();

using (var scope = app.Services.CreateScope())
{
    await DatabaseSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();

// Necesario para los tests de integración (WebApplicationFactory<Program>).
public partial class Program;
