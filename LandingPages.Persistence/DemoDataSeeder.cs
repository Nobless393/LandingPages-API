using System.Text.Json;
using LandingPages.Application.Common;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Identities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LandingPages.Persistence
{
    /// <summary>
    /// Datos de ejemplo para ver la aplicación funcionando nada más arrancar: productos, campañas,
    /// landings con imagen, usuarios de cada rol y leads en distintos estados con su historial.
    /// Solo se ejecuta con DemoData:Enabled = true (activado en appsettings.Development.json)
    /// y solo si la base de datos todavía no tiene productos. Nunca se activa en producción.
    /// </summary>
    public static class DemoDataSeeder
    {
        public const string DefaultPassword = "Demo-1234!";
        public const string ManagerUser = "manager.demo";
        public const string DesignerUser = "disenadora.demo";
        public const string AgentUser = "asesor1.demo";
        public const string SecondAgentUser = "asesor2.demo";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<User>>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoDataSeeder));

            if (await context.Set<Product>().AnyAsync())
                return;

            var password = configuration["DemoData:Password"];
            if (string.IsNullOrWhiteSpace(password))
                password = DefaultPassword;

            var now = DateTimeOffset.UtcNow;

            // --- Productos y campañas ---
            var ingles = new Product { Name = "Ingles" };
            var marketing = new Product { Name = "Marketing" };
            var fotografia = new Product { Name = "Fotografia" };
            context.Set<Product>().AddRange(ingles, marketing, fotografia);
            await context.SaveChangesAsync();

            var cInvierno = Campaign("Invierno 2026 · Inglés", true, ingles, now.AddDays(-40));
            var cMarketing = Campaign("Primavera · Marketing digital", true, marketing, now.AddDays(-30));
            var cFoto = Campaign("Verano · Fotografía", false, fotografia, now.AddDays(-90));
            context.Set<Campaign>().AddRange(cInvierno, cMarketing, cFoto);
            await context.SaveChangesAsync();
            context.Set<ProductCampaigns>().AddRange(
                new ProductCampaigns { ProductId = ingles.Id, CampaignId = cInvierno.Id },
                new ProductCampaigns { ProductId = marketing.Id, CampaignId = cMarketing.Id },
                new ProductCampaigns { ProductId = fotografia.Id, CampaignId = cFoto.Id });

            // --- Landings (con imagen SVG propia) ---
            var lIngles = new Landing
            {
                Id = Guid.NewGuid(),
                TemplateName = "ingles-invierno",
                Title = "Habla inglés con confianza en 12 semanas",
                Description = "Clases en directo con profesores nativos, grupos de máximo 6 personas y un plan adaptado a tu nivel. Déjanos tus datos y te llamamos para una prueba de nivel gratuita.",
                Image = SaveImage("demo-ingles.svg", Svg("#1f4fd8", "#7c3aed", "Hello!", "Inglés")),
                State = true,
                IsVisible = true,
                FormDefinitionJson = Form(
                    Field("nombre", "Nombre completo", "text", true),
                    Field("email", "Correo electrónico", "email", true),
                    Field("telefono", "Teléfono", "tel"),
                    Field("nivel", "Tu nivel actual", "select", false, "Principiante", "Intermedio", "Avanzado"),
                    Field("horario", "¿Cuándo prefieres las clases?", "select", false, "Mañana", "Tarde", "Fin de semana"),
                    Field("novedades", "Acepto recibir novedades", "checkbox")),
                CampaignId = cInvierno.Id,
                Created = now.AddDays(-38)
            };
            var lMarketing = new Landing
            {
                Id = Guid.NewGuid(),
                TemplateName = "marketing-primavera",
                Title = "Aprende marketing digital desde cero",
                Description = "Curso práctico de 8 semanas: redes sociales, SEO, publicidad y analítica con proyectos reales. Plazas limitadas para la edición de primavera.",
                Image = SaveImage("demo-marketing.svg", Svg("#0f766e", "#22c55e", "Growth", "Marketing")),
                State = true,
                IsVisible = true,
                FormDefinitionJson = Form(
                    Field("nombre", "Nombre completo", "text", true),
                    Field("email", "Correo electrónico", "email", true),
                    Field("telefono", "Teléfono", "tel", true),
                    Field("empresa", "Empresa (opcional)", "text"),
                    Field("mensaje", "¿Qué te gustaría conseguir?", "textarea")),
                CampaignId = cMarketing.Id,
                Created = now.AddDays(-28)
            };
            var lFoto = new Landing
            {
                Id = Guid.NewGuid(),
                TemplateName = "fotografia-verano",
                Title = "Taller de fotografía de verano",
                Description = "Edición pasada (campaña cerrada). Se mantiene oculta como ejemplo de landing no publicada.",
                Image = SaveImage("demo-fotografia.svg", Svg("#b45309", "#f43f5e", "Click", "Fotografía")),
                State = true,
                IsVisible = false,
                FormDefinitionJson = Form(
                    Field("nombre", "Nombre completo", "text", true),
                    Field("email", "Correo electrónico", "email", true)),
                CampaignId = cFoto.Id,
                Created = now.AddDays(-85)
            };
            context.Set<Landing>().AddRange(lIngles, lMarketing, lFoto);
            await context.SaveChangesAsync();

            // --- Usuarios de ejemplo (uno por rol, dos asesores) ---
            var manager = await CreateUserAsync(userManager, ManagerUser, "Marta", "Vidal", Roles.Manager, password);
            await CreateUserAsync(userManager, DesignerUser, "Dana", "Ruiz", Roles.Designer, password);
            var agent1 = await CreateUserAsync(userManager, AgentUser, "Luis", "Gómez", Roles.Agent, password);
            var agent2 = await CreateUserAsync(userManager, SecondAgentUser, "Sara", "López", Roles.Agent, password);

            context.UserCampaign.AddRange(
                new UserCampaign { UserId = manager.Id, CampaignId = cInvierno.Id },
                new UserCampaign { UserId = manager.Id, CampaignId = cMarketing.Id },
                new UserCampaign { UserId = agent1.Id, CampaignId = cInvierno.Id },
                new UserCampaign { UserId = agent1.Id, CampaignId = cMarketing.Id },
                new UserCampaign { UserId = agent2.Id, CampaignId = cInvierno.Id },
                new UserCampaign { UserId = agent2.Id, CampaignId = cFoto.Id });
            await context.SaveChangesAsync();

            // --- Leads con su historial (cada paso respeta LeadStatus.CanTransition) ---
            var leads = new (Landing Landing, User? Agent, int DaysAgo, object Data, (int Status, string Note)[] Steps)[]
            {
                (lIngles, null, 0, new { nombre = "Lucía Martín", email = "lucia.martin@example.com", telefono = "600 111 222", nivel = "Intermedio", horario = "Tarde", novedades = true }, []),
                (lIngles, null, 1, new { nombre = "Pablo Ortega", email = "pablo.ortega@example.com", nivel = "Principiante", horario = "Mañana", novedades = false }, []),
                (lIngles, agent1, 3, new { nombre = "Carlos Pérez", email = "carlos.perez@example.com", telefono = "611 222 333", nivel = "Avanzado", horario = "Tarde" },
                    [(2, "Primera llamada: quiere clases por la tarde."), (3, "Hace la prueba de nivel: B2."), (4, "Enviada propuesta del curso intensivo con 10 % de descuento.")]),
                (lIngles, agent1, 6, new { nombre = "Marta Gil", email = "marta.gil@example.com", telefono = "622 333 444", nivel = "Intermedio", horario = "Fin de semana" },
                    [(2, "Contactada por WhatsApp."), (3, "Interesada en grupo de sábados.")]),
                (lIngles, agent2, 9, new { nombre = "Jorge Ruiz", email = "jorge.ruiz@example.com", telefono = "633 444 555", nivel = "Principiante", horario = "Mañana" },
                    [(2, "Llamada de bienvenida."), (3, "Pide información de precios."), (4, "Propuesta enviada."), (5, "Negociando pago en dos plazos."), (6, "Matriculado en el grupo de mañana.")]),
                (lIngles, agent2, 12, new { nombre = "Elena Soto", email = "elena.soto@example.com", telefono = "644 555 666", nivel = "Avanzado", horario = "Tarde" },
                    [(2, "Contactada."), (7, "Ha elegido otra academia por cercanía.")]),
                (lIngles, agent1, 15, new { nombre = "Andrés Molina", email = "andres.molina@example.com", nivel = "Intermedio", horario = "Tarde" },
                    [(2, "No contesta, se deja mensaje."), (8, "Volver a llamar la semana que viene.")]),
                (lMarketing, null, 0, new { nombre = "Nuria Campos", email = "nuria.campos@example.com", telefono = "655 666 777", empresa = "Tienda Nuria", mensaje = "Quiero vender más en Instagram." }, []),
                (lMarketing, agent1, 2, new { nombre = "Raúl Navarro", email = "raul.navarro@example.com", telefono = "666 777 888", mensaje = "Busco cambiar de sector." },
                    [(2, "Llamada inicial, muy motivado.")]),
                (lMarketing, agent1, 5, new { nombre = "Irene Castro", email = "irene.castro@example.com", telefono = "677 888 999", empresa = "Castro Interiorismo", mensaje = "Necesito captar clientes por internet." },
                    [(2, "Contactada."), (3, "Le interesa el módulo de SEO."), (4, "Propuesta enviada con plan para empresas."), (5, "Pide factura a nombre de la empresa.")]),
                (lMarketing, agent1, 8, new { nombre = "Tomás León", email = "tomas.leon@example.com", telefono = "688 999 000", mensaje = "Quiero aprender publicidad en Google." },
                    [(2, "Contactado."), (3, "Interesado."), (4, "Propuesta enviada."), (6, "Pago completado.")]),
                (lMarketing, null, 4, new { nombre = "Sofía Herrera", email = "sofia.herrera@example.com", telefono = "699 000 111", mensaje = "¿Hay horario de tarde?" }, []),
                (lFoto, agent2, 70, new { nombre = "Diego Romero", email = "diego.romero@example.com" },
                    [(2, "Contactado."), (6, "Inscrito en el taller de julio.")]),
                (lFoto, agent2, 75, new { nombre = "Paula Vega", email = "paula.vega@example.com" },
                    [(7, "Sin plazas en sus fechas.")]),
            };

            foreach (var (landing, agent, daysAgo, data, steps) in leads)
            {
                var created = now.AddDays(-daysAgo).AddHours(-3 - steps.Length);
                var lead = new Lead
                {
                    Id = Guid.NewGuid(),
                    LandingId = landing.Id,
                    CampaignId = landing.CampaignId,
                    AssignedTo = agent?.Id,
                    ManagementLeadId = steps.Length > 0 ? steps[^1].Status : LeadStatus.New,
                    ResponseDataJson = JsonSerializer.Serialize(data),
                    Created = created,
                    LastModified = created.AddHours(steps.Length)
                };
                context.Set<Lead>().Add(lead);
                context.Set<LeadConsent>().Add(new LeadConsent
                {
                    Id = Guid.NewGuid(),
                    LeadId = lead.Id,
                    IpAddress = "127.0.0.1",
                    AcceptedTerms = true,
                    ConsentDate = created,
                    Created = created
                });
                context.Set<LeadStatusHistory>().Add(new LeadStatusHistory
                {
                    LeadId = lead.Id,
                    ManagementLeadId = LeadStatus.New,
                    Description = "Nuevo registro",
                    Created = created
                });
                for (var i = 0; i < steps.Length; i++)
                {
                    context.Set<LeadStatusHistory>().Add(new LeadStatusHistory
                    {
                        LeadId = lead.Id,
                        ManagementLeadId = steps[i].Status,
                        Description = steps[i].Note,
                        Created = created.AddHours(i + 1),
                        CreatedBy = agent?.UserName
                    });
                }
            }
            await context.SaveChangesAsync();

            logger.LogWarning(
                "Datos de ejemplo creados. Usuarios: {Manager}, {Designer}, {Agent1}, {Agent2} (contraseña: {Password}). Landing pública: /l/Ingles",
                ManagerUser, DesignerUser, AgentUser, SecondAgentUser, password);
        }

        private static Campaign Campaign(string name, bool active, Product product, DateTimeOffset created)
            => new() { Name = name, IsActive = active, ProductId = product.Id, Created = created };

        private static async Task<User> CreateUserAsync(
            UserManager<User> userManager, string userName, string names, string lastNames, string role, string password)
        {
            var user = new User
            {
                UserName = userName,
                Email = $"{userName}@example.com",
                Names = names,
                LastNames = lastNames,
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"No se pudo crear el usuario de ejemplo {userName}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
            await userManager.AddToRoleAsync(user, role);
            return user;
        }

        private static object Field(string name, string label, string type, bool required = false, params string[] options)
            => options.Length > 0
                ? new { name, label, type, required, options }
                : new { name, label, type, required };

        private static string Form(params object[] fields)
            => JsonSerializer.Serialize(new { fields });

        private static string SaveImage(string fileName, string svg)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), LandingImageStorage.FolderName);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, fileName), svg);
            return LandingImageStorage.PublicPrefix + fileName;
        }

        /// <summary>Ilustración sencilla (degradado, formas y un texto) para que las landings de ejemplo tengan imagen.</summary>
        private static string Svg(string from, string to, string big, string small) => $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 960 720" width="960" height="720">
              <defs>
                <linearGradient id="g" x1="0" y1="0" x2="1" y2="1">
                  <stop offset="0" stop-color="{from}"/><stop offset="1" stop-color="{to}"/>
                </linearGradient>
              </defs>
              <rect width="960" height="720" fill="url(#g)"/>
              <circle cx="760" cy="150" r="190" fill="#ffffff" fill-opacity="0.12"/>
              <circle cx="180" cy="610" r="240" fill="#ffffff" fill-opacity="0.10"/>
              <circle cx="840" cy="620" r="90" fill="#ffffff" fill-opacity="0.16"/>
              <rect x="80" y="250" width="520" height="230" rx="28" fill="#ffffff" fill-opacity="0.14"/>
              <text x="120" y="400" font-family="Segoe UI, Roboto, Helvetica, Arial, sans-serif" font-size="120" font-weight="700" fill="#ffffff">{big}</text>
              <text x="124" y="455" font-family="Segoe UI, Roboto, Helvetica, Arial, sans-serif" font-size="34" fill="#ffffff" fill-opacity="0.85">{small}</text>
            </svg>
            """;
    }
}
