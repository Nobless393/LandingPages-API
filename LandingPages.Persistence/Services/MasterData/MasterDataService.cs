using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Services.Master;

namespace LandingPages.Persistence.Services.MasterData
{
    public class MasterDataService : IMasterDataService
    {
        private static readonly List<GetIdentificationTypeResponse> IdentificationTypes =
        [
            new() { Id = "CC", Value = "Cédula de ciudadanía", ScrCode = "CC" },
            new() { Id = "CE", Value = "Cédula de extranjería", ScrCode = "CE" },
            new() { Id = "PA", Value = "Pasaporte", ScrCode = "PA" },
            new() { Id = "NIT", Value = "NIT", ScrCode = "NIT" }
        ];

        private static readonly List<GetCountriesResponse> Countries =
        [
            new() { Id = "CO", Value = "Colombia" },
            new() { Id = "MX", Value = "México" },
            new() { Id = "PE", Value = "Perú" },
            new() { Id = "EC", Value = "Ecuador" }
        ];

        private static readonly Dictionary<string, List<GetCitiesResponse>> CitiesByCountry = new()
        {
            ["CO"] =
            [
                new() { Id = "11001", Value = "Bogotá D.C." },
                new() { Id = "05001", Value = "Medellín" },
                new() { Id = "76001", Value = "Cali" },
                new() { Id = "08001", Value = "Barranquilla" }
            ]
        };

        public Task<List<GetIdentificationTypeResponse>> GetIdentificationType()
            => Task.FromResult(IdentificationTypes);

        public Task<List<GetCountriesResponse>> GetCountries()
            => Task.FromResult(Countries);

        public Task<List<GetCitiesResponse>> GetCities(string countryId)
            => Task.FromResult(CitiesByCountry.TryGetValue(countryId?.ToUpperInvariant() ?? string.Empty, out var cities) ? cities : []);
    }
}
