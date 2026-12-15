using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Leads;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Leads;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Lead : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/lead")
                .WithTags(nameof(Lead))
                .WithOpenApi();

            // Formulario público de la landing: solo API key, con límite de peticiones.
            group.MapPost("/addlead", AddLeadRequest)
                .RequireAuthorization(Policies.ApiKeyOnly)
                .RequireRateLimiting(Policies.PublicFormsRateLimit)
                .Produces<LeadResponse>(StatusCodes.Status201Created)
                .ProducesValidationProblem();

            group.MapGet("/getleads", GetLeads)
                .RequireAuthorization(Policies.AdminOrManager)
                .Produces<List<LeadDto>>(StatusCodes.Status200OK);

            group.MapGet("/{leadId:guid}", GetLeadById)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<LeadTempDto>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPut("/updatestatus", UpdateLeadStatus)
                .RequireAuthorization(Policies.AdminOrManager)
                .Produces<LeadResponse>(StatusCodes.Status200OK)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPut("/assign-user", AssignUserToLead)
                .RequireAuthorization(Policies.AdminOrManager)
                .Produces<string>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapGet("/assigned/{userId:guid}", GetLeadsByAssignedUser)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<LeadTempDto>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden);

            group.MapGet("/unassignedLeads", GetUnassignedLeads)
                .RequireAuthorization(Policies.AdminOrManager)
                .Produces<List<LeadDto>>(StatusCodes.Status200OK);

            group.MapGet("/unassignedLeadsById/{userId:guid}", GetUnassignedLeadsById)
                .RequireAuthorization(Policies.AllRoles)
                .Produces<List<LeadTempDto>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status403Forbidden);
        }

        public static async Task<IResult> AddLeadRequest(HttpContext context, [FromBody] LeadRequest leadRequest, ISender sender)
        {
            var ipAddress = context.Connection.RemoteIpAddress?.ToString();
            var result = await sender.Send(new AddLeadRequestCommand(leadRequest, ipAddress));

            return result.Match(
                response => Results.Created($"/api/v1/lead/{response.LeadId}", response),
                ApiResults.Problem);
        }

        public static async Task<IResult> GetLeads(ISender sender)
            => (await sender.Send(new GetLeadsQuery())).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetLeadById(ISender sender, Guid leadId)
            => (await sender.Send(new GetLeadByIdQuery(leadId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> UpdateLeadStatus([FromQuery] Guid leadId, [FromBody] LeadRequest request, ISender sender)
            => (await sender.Send(new UpdateLeadStatusCommand(leadId, request))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> AssignUserToLead([FromBody] AssignUserToLeadRequest request, ISender sender)
            => (await sender.Send(new AssignUserToLeadCommand(request))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetLeadsByAssignedUser(Guid userId, ISender sender)
            => (await sender.Send(new GetLeadsByUserQuery(userId))).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetUnassignedLeads(ISender sender)
            => (await sender.Send(new GetUnassignedLeadsQuery())).Match(Results.Ok, ApiResults.Problem);

        public static async Task<IResult> GetUnassignedLeadsById(Guid userId, ISender sender)
            => (await sender.Send(new GetUnassignedLeadsByIdUserQuery(userId))).Match(Results.Ok, ApiResults.Problem);
    }
}
