using System.Security.Cryptography;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Identities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LandingPages.Persistence
{
    /// <summary>
    /// Prepara la base de datos al arrancar: migraciones, roles, estados de los leads,
    /// módulos/permisos y el primer administrador.
    /// </summary>
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            var environment = services.GetRequiredService<IHostEnvironment>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseSeeder));
            var context = services.GetRequiredService<ApplicationDbContext>();

            if (configuration.GetValue("Database:MigrateOnStartup", true))
            {
                // SQL Server usa las migraciones; otros proveedores (SQLite en los tests) crean el esquema directamente.
                if (context.Database.IsSqlServer())
                    await context.Database.MigrateAsync();
                else
                    await context.Database.EnsureCreatedAsync();
            }

            await SeedRolesAsync(services);
            await SeedLeadStatusesAsync(context, logger);
            await SeedModulesAsync(context);
            await SeedAdminAsync(services, configuration, environment, logger);

            // Datos de ejemplo: solo si se activa expresamente (appsettings.Development.json lo hace).
            if (configuration.GetValue("DemoData:Enabled", false))
                await DemoDataSeeder.SeedAsync(services);
        }

        private static async Task SeedRolesAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<Role>>();
            foreach (var roleName in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    await roleManager.CreateAsync(new Role { Name = roleName });
            }
        }

        private static async Task SeedLeadStatusesAsync(ApplicationDbContext context, ILogger logger)
        {
            if (!await context.Set<ManagementLead>().AnyAsync())
            {
                // Uno a uno y en orden, para que los ids coincidan con las constantes de LeadStatus.
                foreach (var (_, name) in LeadStatus.Names.OrderBy(s => s.Key))
                {
                    context.Set<ManagementLead>().Add(new ManagementLead
                    {
                        StateManagement = name,
                        Created = DateTimeOffset.UtcNow
                    });
                    await context.SaveChangesAsync();
                }
            }

            var stored = await context.Set<ManagementLead>().ToDictionaryAsync(s => s.Id, s => s.StateManagement);
            var missing = LeadStatus.Names.Keys.Where(id => !stored.ContainsKey(id)).ToList();
            if (missing.Count > 0)
                logger.LogWarning("Faltan estados de lead con id {Ids} en la tabla ManagementLeads.", string.Join(", ", missing));
        }

        private static async Task SeedModulesAsync(ApplicationDbContext context)
        {
            if (await context.Modules.AnyAsync())
                return;

            context.Modules.AddRange(
                new Module { Name = "Campañas", Description = "Gestión de campañas" },
                new Module { Name = "Landings", Description = "Gestión de landing pages" },
                new Module { Name = "Leads", Description = "Gestión de leads" },
                new Module { Name = "Administración", Description = "Administración del sistema" });

            context.Permissions.AddRange(
                new Permission { Name = "Ver", Description = "Ver" },
                new Permission { Name = "Crear", Description = "Crear" },
                new Permission { Name = "Editar", Description = "Editar" });

            await context.SaveChangesAsync();
        }

        private static async Task SeedAdminAsync(
            IServiceProvider services, IConfiguration configuration, IHostEnvironment environment, ILogger logger)
        {
            var userManager = services.GetRequiredService<UserManager<User>>();

            if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
                return;

            var userName = configuration["SeedAdmin:UserName"] ?? "admin";
            var email = configuration["SeedAdmin:Email"] ?? "admin@example.com";
            var password = configuration["SeedAdmin:Password"];
            var generated = false;

            if (string.IsNullOrWhiteSpace(password))
            {
                if (!environment.IsDevelopment())
                {
                    logger.LogWarning("No hay administrador. Configura SeedAdmin:Password para crear el primero.");
                    return;
                }

                // En desarrollo se genera una contraseña aleatoria y se muestra una sola vez en la consola.
                password = $"Adm-{Convert.ToHexString(RandomNumberGenerator.GetBytes(6))}a9!";
                generated = true;
            }

            var admin = new User
            {
                UserName = userName,
                Email = email,
                Names = "Administrador",
                LastNames = "Sistema",
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true
            };

            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("No se pudo crear el administrador: {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, Roles.Admin);

            if (generated)
                logger.LogWarning(
                    "Administrador creado. Usuario: {UserName} | Contraseña temporal: {Password} (cámbiala con /api/v1/auth/change-password)",
                    userName, password);
            else
                logger.LogInformation("Administrador '{UserName}' creado.", userName);
        }
    }
}
