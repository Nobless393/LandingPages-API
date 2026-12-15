using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Services.Master;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Master : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            // Datos de catálogo para los formularios (públicos con la API key).
            var group = app.MapGroup("/api/v1/master")
                .WithTags("Master")
                .RequireAuthorization(Policies.StaffOrApiKey)
                .WithOpenApi();

            group.MapGet("/identificationtype", GetIdentificationType)
                .Produces<List<GetIdentificationTypeResponse>>(StatusCodes.Status200OK);

            group.MapGet("/countries", GetCountries)
                .Produces<List<GetCountriesResponse>>(StatusCodes.Status200OK);

            group.MapGet("/cities", GetCities)
                .Produces<List<GetCitiesResponse>>(StatusCodes.Status200OK);
        }

        public static async Task<IResult> GetIdentificationType([FromServices] IMasterDataService masterService)
            => Results.Ok(await masterService.GetIdentificationType());

        public static async Task<IResult> GetCountries([FromServices] IMasterDataService masterService)
            => Results.Ok(await masterService.GetCountries());

        /// <param name="countryId">Código del país, por ejemplo CO.</param>
        public static async Task<IResult> GetCities([FromServices] IMasterDataService masterService, [FromQuery] string countryId)
            => Results.Ok(await masterService.GetCities(countryId));
    }
}
