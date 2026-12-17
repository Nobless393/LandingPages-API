using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Users;
using LandingPages.Contracts.Users.Auth;
using LandingPages.Contracts.Common.Constants;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class User : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var userGroup = app.MapGroup("/api/v1/user")
                .WithTags(nameof(User))
                
                .WithOpenApi();

            userGroup.MapGet("/getallusers", GetAllUsers)
                .Produces<List<UserResponse>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequireAuthorization(Policies.AdminOrManager);

            // Admin: cualquier rol. Manager: solo usuarios con rol Agent (se comprueba en AuthService).
            userGroup.MapPost("/registeruser", UserRegister)
                .Produces<RegisterUserResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization(Policies.AdminOrManager);

            userGroup.MapPut("/updateuser", UpdateUser)
                .Produces<UpdateUserResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .RequireAuthorization(Policies.AdminOrManager);
        }

        public async Task<IResult> GetAllUsers(IAuthService authService)
        {
            var result = await authService.GetAllUsers();

            return result.Match(
                users => Results.Ok(users),
                error => ApiResults.Problem(error)
            );
        }

        public async Task<IResult> UserRegister(IAuthService authService, [FromBody] DomainRegisterRequest registerRequest)
        {
            var result = await authService.DomainRegister(registerRequest);

            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error)
            );
        }

        public async Task<IResult> UpdateUser(IAuthService authService, [FromBody] UpdateUserRequest updateUserRequest)
        {
            var result = await authService.UpdateUser(updateUserRequest);

            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error)
            );
        }
    }
}
