using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.LeadStatusHistories;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.LeadStatusHistories;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class LeadHistory : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/leadstatushistory")
                .WithTags(nameof(LeadHistory))
                .RequireAuthorization(Policies.AllRoles)
                .WithOpenApi();

            group.MapGet("/{leadId:guid}", GetLeadStatusHistoryByLeadId)
                .Produces<List<LeadStatusHistoryVm>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPost("/handlingLead", CreateLeadStatusHistory)
                .Produces<int>(StatusCodes.Status201Created)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status403Forbidden);
        }

        private static async Task<IResult> CreateLeadStatusHistory([FromBody] LeadStatusHistoryRequest request, ISender sender)
            => (await sender.Send(new AddLeadStatusHistoryCommand(request)))
                .Match(id => Results.Created($"/api/v1/leadstatushistory/{request.LeadId}", id), ApiResults.Problem);

        private static async Task<IResult> GetLeadStatusHistoryByLeadId(ISender sender, Guid leadId)
            => (await sender.Send(new GetLeadStatusHistoryByLeadIdQuery(leadId))).Match(Results.Ok, ApiResults.Problem);
    }
}
