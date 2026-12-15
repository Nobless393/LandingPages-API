using Carter;
using LandingPages.Api.Extensions;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Users.Auth;
using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Authentication : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var authGroup = app.MapGroup("/api/v1/auth")
                .WithTags(nameof(Authentication))
                .WithOpenApi();

            authGroup.MapPost("/login", UserLogin)
                .AllowAnonymous()
                .RequireRateLimiting(Policies.PublicFormsRateLimit)
                .Produces<AuthResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized);

            authGroup.MapPost("/refresh", Refresh)
                .AllowAnonymous()
                .RequireRateLimiting(Policies.PublicFormsRateLimit)
                .Produces<AuthResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized);

            authGroup.MapPost("/change-password", ChangePassword)
                .RequireAuthorization()
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status400BadRequest);
        }

        public static async Task<IResult> UserLogin(IAuthService authService, [FromBody] AuthRequest authRequest)
        {
            var result = await authService.Login(authRequest);
            return result.Match(Results.Ok, ApiResults.Problem);
        }

        public static async Task<IResult> Refresh(IAuthService authService, [FromBody] RefreshTokenRequest request)
        {
            var result = await authService.RefreshToken(request);
            return result.Match(Results.Ok, ApiResults.Problem);
        }

        public static async Task<IResult> ChangePassword(IAuthService authService, [FromBody] ChangePasswordRequest request)
        {
            var result = await authService.ChangePassword(request);
            return result.Match(Results.NoContent, ApiResults.Problem);
        }
    }
}
