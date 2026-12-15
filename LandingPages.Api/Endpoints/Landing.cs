using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Landings;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Landings;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Landing : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/landing")
                .WithTags(nameof(Landing))
                .WithOpenApi();

            group.MapGet("/getlandings", GetLandings)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<LandingProd>>(StatusCodes.Status200OK);

            group.MapPost("/addlanding", AddLandingRequest)
                .RequireAuthorization(Policies.ContentEditors)
                .DisableAntiforgery() // API con JWT en cabecera, sin cookies: no aplica CSRF
                .Accepts<LandingRequest>("multipart/form-data")
                .Produces<LandingResponse>(StatusCodes.Status201Created)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status409Conflict);

            // Pública (API key): la usa la propia landing para pintarse.
            group.MapGet("/{landingId:guid}", GetLandingById)
                .RequireAuthorization(Policies.StaffOrApiKey)
                .Produces<LandingProd>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPut("/{landingId:guid}", UpdateLanding)
                .RequireAuthorization(Policies.ContentEditors)
                .DisableAntiforgery()
                .Accepts<LandingRequest>("multipart/form-data")
                .Produces<LandingResponse>(StatusCodes.Status200OK)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapGet("/landingsbyuserId/{userId:guid}", GetLandingsByUserId)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<LandingProd>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden);

            group.MapGet("/landing-by-product/{productName}", GetLandingByProductName)
                .RequireAuthorization(Policies.StaffOrApiKey)
                .Produces<LandingProd>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapDelete("/{landingId:guid}", DeleteLanding)
                .RequireAuthorization(Policies.ContentEditors)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict);
        }

        public static async Task<IResult> GetLandings(ISender sender)
            => (await sender.Send(new GetLandingsQuery())).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> AddLandingRequest([FromForm] LandingRequest landingRequest, ISender sender)
            => (await sender.Send(new AddLandingRequestCommand(landingRequest)))
                .Match(response => Results.Created($"/api/v1/landing/{response.LandingId}", response), ApiResults.Problem);

        public static async Task<IResult> GetLandingById(ISender sender, Guid landingId)
            => (await sender.Send(new GetLandingByIdQuery(landingId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> UpdateLanding(Guid landingId, [FromForm] LandingRequest landingRequest, ISender sender)
            => (await sender.Send(new UpdateLandingCommand(landingId, landingRequest))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> DeleteLanding(Guid landingId, ISender sender)
            => (await sender.Send(new DeleteLandingCommand(landingId))).Match(Results.NoContent, ApiResults.Problem);

        public static async Task<IResult> GetLandingsByUserId(Guid userId, ISender sender)
            => (await sender.Send(new GetLandingsByUserIdQuery(userId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetLandingByProductName(ISender sender, string productName)
            => (await sender.Send(new GetLandingByProductNameQuery(productName))).Match(Results.Ok, ApiResults.Problem);
    }
}
