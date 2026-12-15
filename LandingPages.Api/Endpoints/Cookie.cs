using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Cookies;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Cookies;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Cookie : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/cookies")
               .WithTags(nameof(Cookie))
               .WithOpenApi();

            // Lo llama la landing pública con la API key.
            group.MapPost("/register-cookie", RegisterCookie)
                .RequireAuthorization(Policies.ApiKeyOnly)
                .RequireRateLimiting(Policies.PublicFormsRateLimit)
                .Produces(StatusCodes.Status201Created)
                .ProducesValidationProblem();
        }

        public static async Task<IResult> RegisterCookie(HttpContext context, [FromBody] CookiesRequest request, ISender sender)
        {
            // RemoteIpAddress ya tiene en cuenta X-Forwarded-For si hay un proxy de confianza configurado.
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
            var userAgent = context.Request.Headers.UserAgent.ToString();
            var language = context.Request.Headers.AcceptLanguage.ToString();

            var result = await sender.Send(new RegisterCookieCommand(request, ipAddress, userAgent, language));

            return result.Match(_ => Results.Created(), ApiResults.Problem);
        }
    }
}
