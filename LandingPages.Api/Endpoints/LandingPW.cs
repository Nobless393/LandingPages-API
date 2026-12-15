using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.LandingsPw;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Landings;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class LandingPW : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/landingPW")
                .WithTags(nameof(LandingPW))
                .WithOpenApi();

            group.MapPut("/{landingId:guid}", UpdateLandingPw)
                .RequireAuthorization(Policies.ContentEditors)
                .Accepts<LandingPwRequest>("application/json")
                .Produces(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);
        }

        public static async Task<IResult> UpdateLandingPw(Guid landingId, [FromBody] LandingPwRequest request, ISender sender)
        {
            var result = await sender.Send(new UpdateLandingPwCommand(landingId, request.IsVisible));

            return result.Match(
                () => Results.Ok(new { LandingId = landingId, request.IsVisible }),
                ApiResults.Problem);
        }
    }
}
