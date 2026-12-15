using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Roles;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Api.Endpoints
{
    public class Role : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/role")
               .WithTags(nameof(Role))
               .WithOpenApi()
               .RequireAuthorization(Policies.AdminOrManager);

            group.MapGet("/getroles", GetRoles)
                .Produces<List<RoleResponse>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest);
        }

        public async Task<IResult> GetRoles(IAuthService authService)
        {
            var result = await authService.GetAllRoles();

            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error)
            );
        }
    }
}
