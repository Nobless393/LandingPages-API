using LandingPages.Contracts.Services.Master;

namespace LandingPages.Application.Interfaces
{
    public interface IMasterDataService
    {
        Task<List<GetIdentificationTypeResponse>> GetIdentificationType();
        Task<List<GetCountriesResponse>> GetCountries();
        Task<List<GetCitiesResponse>> GetCities(string countryId);
    }
}
