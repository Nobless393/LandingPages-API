using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    public class GetLandingsQueryHandler : IQueryHandler<GetLandingsQuery, List<LandingProd>>
    {
        private readonly ILandingRepository _landingRepository;

        public GetLandingsQueryHandler(ILandingRepository landingRepository)
        {
            _landingRepository = landingRepository;
        }

        public async Task<Result<List<LandingProd>>> Handle(GetLandingsQuery request, CancellationToken cancellationToken)
        {
            var landing = await _landingRepository
            .FindAllAsQueryable()
            .Include(i => i.Campaign)
            .ThenInclude(th => th.ProductCampaigns)
            .Select(response => new LandingProd(
                response.Id,
                response.TemplateName,
                response.Title,
                response.Description,
                response.Image,
                response.State,
                response.IsVisible,
                response.FormDefinitionJson,
                new CampaignNoProdDto(
                    response.CampaignId,
                    response.Campaign.ProductCampaigns.FirstOrDefault().Campaign.Name,
                    response.Campaign.ProductCampaigns.FirstOrDefault().Campaign.IsActive)
                )).ToListAsync(cancellationToken);

            return Result.Success(landing);
        }
    }
}
