using System.Text;
using Ardalis.GuardClauses;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Settings;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Interfaces;
using LandingPages.Persistence.Repository;
using LandingPages.Persistence.Services.Authentication;
using LandingPages.Persistence.Services.Email;
using LandingPages.Persistence.Services.MasterData;
using LandingPages.Persistence.Services.UserRoleManagement;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LandingPages.Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection RegisterPersistence(
            this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = Guard.Against.NullOrEmpty(
               configuration.GetConnectionString("DefaultConnection"),
               message: "Connection string 'DefaultConnection' not found.");

            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
                options.UseSqlServer(connectionString);
            });

            services.AddCustomAuthentication(configuration);
            services.AddCustomAuthorization();

            services.AddScoped<IUnitOfWork>(sp =>
                sp.GetRequiredService<ApplicationDbContext>());

            services
                .AddIdentityCore<User>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = 8;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<Role>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.AddSingleton(TimeProvider.System);
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICurrentUser, CurrentUser>();

            services.AddTransient<IMasterDataService, MasterDataService>();

            services.Configure<SmtpSettings>(configuration.GetSection(SmtpSettings.SectionName));
            services.AddScoped<IEmailSender, SmtpEmailSender>();

            services.AddScoped<IFileValidator, FileValidator>();

            services.AddScoped<ILandingRepository, LandingRepository>();
            services.AddScoped<ICampaignRepository, CampaignRepository>();
            services.AddScoped<ILeadRepository, LeadRepository>();
            services.AddScoped<ILeadConsentRepository, LeadConsentRepository>();
            services.AddScoped<ICookieRepository, CookieRepository>();
            services.AddScoped<ILeadStatusHistoryRepository, LeadStatusHistoryRepository>();
            services.AddScoped<IStateLeadRepository, StateLeadRepository>();
            services.AddScoped<IUserCampaignRepository, UserCampaignRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IProductCampaignRepository, ProductCampaignRepository>();

            return services;
        }

        private static IServiceCollection AddCustomAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(Policies.ApiKeyOnly, policy =>
                    policy.RequireAssertion(HasValidApiKey));

                options.AddPolicy(Policies.StaffOrApiKey, policy =>
                    policy.RequireAssertion(context =>
                        Roles.All.Any(context.User.IsInRole) || HasValidApiKey(context)));

                options.AddPolicy(Policies.OnlyAdmin, policy => policy.RequireRole(Roles.Admin));
                options.AddPolicy(Policies.AdminOrManager, policy => policy.RequireRole(Roles.Admin, Roles.Manager));
                options.AddPolicy(Policies.ContentEditors, policy =>
                    policy.RequireRole(Roles.Admin, Roles.Manager, Roles.Designer));
                options.AddPolicy(Policies.AllRoles, policy => policy.RequireRole(Roles.All));
            });

            return services;
        }

        private static bool HasValidApiKey(AuthorizationHandlerContext context)
        {
            if (context.Resource is not HttpContext http)
                return false;

            var configuration = http.RequestServices.GetRequiredService<IConfiguration>();
            return ApiKeyValidator.IsValid(http, configuration);
        }

        private static IServiceCollection AddCustomAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSection = configuration.GetSection(JwtSettings.SectionName);
            services.AddOptions<JwtSettings>()
                .Bind(jwtSection)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
            Guard.Against.NullOrEmpty(jwtSettings.Secret, message: "No key found by 'JwtSettings:Secret' name");
            if (Encoding.UTF8.GetByteCount(jwtSettings.Secret) < 32)
                throw new InvalidOperationException("'JwtSettings:Secret' debe tener al menos 32 caracteres.");

            var tokenValidationParameters = JwtTokenParameters.Create(jwtSettings, validateLifetime: true);

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.MapInboundClaims = true;
                options.TokenValidationParameters = tokenValidationParameters;
            });

            return services;
        }
    }

    public static class JwtTokenParameters
    {
        public static TokenValidationParameters Create(JwtSettings settings, bool validateLifetime) => new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret!)),
            ValidateIssuer = true,
            ValidIssuer = settings.ValidIssuer,
            ValidateAudience = true,
            ValidAudience = settings.ValidAudience,
            ValidateLifetime = validateLifetime,
            RequireExpirationTime = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }
}
