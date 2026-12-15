using Carter;
using LandingPages.Application;
using LandingPages.Application.Common;
using LandingPages.Infrastructure;
using LandingPages.Persistence;
using Microsoft.Extensions.FileProviders;
using Serilog;

namespace LandingPages.Api.Extensions
{
    public static class StartupHelper
    {
        public static WebApplication ConfigureServices(this WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((context, loggerConfig) =>
                loggerConfig.ReadFrom.Configuration(context.Configuration));

            builder.Services
                .RegisterWebServices(builder.Configuration)
                .RegisterApplication()
                .RegisterInfrastructure(builder.Configuration)
                .RegisterPersistence(builder.Configuration);

            return builder.Build();
        }

        public static WebApplication ConfigurePipeline(this WebApplication app)
        {
            app.UseForwardedHeaders();
            app.UseExceptionHandler();

            if (!app.Environment.IsDevelopment())
                app.UseHsts();

            app.UseHttpsRedirection();

            var filesPath = Path.Combine(Directory.GetCurrentDirectory(), LandingImageStorage.FolderName);
            Directory.CreateDirectory(filesPath);

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(filesPath),
                RequestPath = "/Files",
                OnPrepareResponse = ctx => ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
            });

            app.UseCors(DependencyInjection.CorsPolicyName);
            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            // Swagger solo en desarrollo, salvo que se active explícitamente con Swagger:Enabled=true.
            if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
                .AllowAnonymous()
                .ExcludeFromDescription();

            app.MapCarter();

            return app;
        }
    }
}
