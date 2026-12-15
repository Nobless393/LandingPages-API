using System.Threading.RateLimiting;
using Carter;
using LandingPages.Api.Infrastructure;
using LandingPages.Contracts.Common.Constants;
using Microsoft.AspNetCore.HttpOverrides;

namespace LandingPages.Api.Extensions
{
    public static class DependencyInjection
    {
        public const string CorsPolicyName = "CorsPolicy";

        public static IServiceCollection RegisterWebServices(
            this IServiceCollection services, IConfiguration configuration)
        {
            services.AddExceptionHandler<CustomExceptionHandler>();
            services.AddProblemDetails();
            services.AddHttpContextAccessor();
            services.AddEndpointsApiExplorer();
            services.AddSwagger();
            services.AddCarter();

            services.AddCors(options =>
            {
                var origins = (configuration["AllowedOrigins"] ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                options.AddPolicy(CorsPolicyName, policy =>
                {
                    if (origins.Length == 0 || origins.Contains("*"))
                        policy.AllowAnyOrigin();
                    else
                        policy.WithOrigins(origins);

                    policy.AllowAnyHeader().AllowAnyMethod();
                });
            });

            // Detrás de un proxy (Nginx, IIS, Azure, etc.) la IP real llega en X-Forwarded-For.
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (configuration.GetValue<bool>("ReverseProxy:TrustAll"))
                {
                    options.KnownNetworks.Clear();
                    options.KnownProxies.Clear();
                }
            });

            // Límite de peticiones por IP para login y formularios públicos (evita spam y fuerza bruta).
            var permitPerMinute = configuration.GetValue("RateLimiting:PublicFormsPerMinute", 20);
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(Policies.PublicFormsRateLimit, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        }));
            });

            return services;
        }
    }
}
