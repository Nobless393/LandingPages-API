using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Leads;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.Common.Constants;
using MediatR;

namespace LandingPages.Api.Endpoints
{
    public class StateLead : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/statelead")
                .WithTags(nameof(StateLead))
                .WithOpenApi()
                .RequireAuthorization(Policies.AllRoles);

            group.MapGet("/getstatesleads", GetStatesLeads)
                .Produces<List<StateLeadVm>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest);

            group.MapGet("/{stateLeadId:int}", GetStateLeadById)
                .Produces<StateLeadVm>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);
        }

        public async Task<IResult> GetStatesLeads(ISender sender)
        {
            var result = await sender.Send(new GetStatesLeadsQuery());
            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error));
        }

        public async Task<IResult> GetStateLeadById(ISender sender, int stateLeadId)
        {
            var result = await sender.Send(new GetStateLeadByIdQuery(stateLeadId));
            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error));
        }
    }
}
