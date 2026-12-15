using FluentValidation;
using LandingPages.Application.Behaviors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LandingPages.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection RegisterApplication(
            this IServiceCollection services)
        {
            var assembly = typeof(DependencyInjection).Assembly;

            services.AddMediatR(configure =>
            {
                configure.RegisterServicesFromAssembly(assembly);
                configure.AddOpenBehavior(typeof(ValidationBehavior<,>));
                configure.AddOpenBehavior(typeof(LoggingBehavior<,>));
            });

            services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

            return services;
        }
    }
}
