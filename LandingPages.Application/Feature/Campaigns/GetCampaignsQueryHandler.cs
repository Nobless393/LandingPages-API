using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Product;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Campaigns
{
    public class GetCampaignsQueryHandler : IQueryHandler<GetCampaignsQuery, List<CampaignDto>>
    {
        private readonly ICampaignRepository _campaignRepository;

        public GetCampaignsQueryHandler(ICampaignRepository campaignRepository)
        {
            _campaignRepository = campaignRepository;
        }

        public async Task<Result<List<CampaignDto>>> Handle(GetCampaignsQuery request, CancellationToken cancellationToken)
        {
            var campaigns = await _campaignRepository
            .FindAllAsQueryable()
            .Select(response => new CampaignDto(
                response.Id,
                response.Name,
                response.IsActive,
                new ProductVm(
                    response.ProductId,
                    response.ProductCampaigns.FirstOrDefault().Product.Name
                )))
            .ToListAsync(cancellationToken);

            return Result.Success(campaigns);
        }
    }
}
