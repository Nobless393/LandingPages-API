using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Campaigns;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Common.Constants;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Campaign : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/campaign")
                .WithTags(nameof(Campaign))
                .WithOpenApi();

            group.MapGet("/getcampaigns", GetCampaigns)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<CampaignDto>>(StatusCodes.Status200OK);

            group.MapPost("/addcampaign", AddCampaignRequest)
                .RequireAuthorization(Policies.ContentEditors)
                .Produces<int>(StatusCodes.Status201Created)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status409Conflict);

            group.MapGet("/{campaignId:int}", GetCampaignById)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<CampaignDto>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPut("/{campaignId:int}", UpdateCampaign)
                .RequireAuthorization(Policies.ContentEditors)
                .Produces<CampaignResponse>(StatusCodes.Status200OK)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapGet("/by-user/{userId:guid}", GetCampaignsByUserId)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<CampaignDto>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden);

            group.MapDelete("/{campaignId:int}", DeleteCampaign)
                .RequireAuthorization(Policies.ContentEditors)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict);
        }

        public static async Task<IResult> GetCampaigns(ISender sender)
            => (await sender.Send(new GetCampaignsQuery())).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> AddCampaignRequest([FromBody] CampaignRequest campaignRequest, ISender sender)
            => (await sender.Send(new AddCampaignRequestCommand(campaignRequest)))
                .Match(id => Results.Created($"/api/v1/campaign/{id}", id), ApiResults.Problem);

        public static async Task<IResult> GetCampaignById(ISender sender, int campaignId)
            => (await sender.Send(new GetCampaignByIdQuery(campaignId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> UpdateCampaign(int campaignId, [FromBody] CampaignRequest campaignRequest, ISender sender)
            => (await sender.Send(new UpdateCampaignCommand(campaignId, campaignRequest))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetCampaignsByUserId(Guid userId, ISender sender)
            => (await sender.Send(new GetCampaignsByUserIdQuery(userId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> DeleteCampaign(int campaignId, ISender sender)
            => (await sender.Send(new DeleteCampaignCommand(campaignId))).Match(Results.NoContent, ApiResults.Problem);
    }
}
