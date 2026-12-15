using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Product;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Campaigns
{
    public class GetCampaignByIdQueryHandler : IQueryHandler<GetCampaignByIdQuery, CampaignDto>
    {
        private readonly ICampaignRepository _campaignRepository;
        private readonly IProductRepository _productRepository;

        public GetCampaignByIdQueryHandler(ICampaignRepository campaignRepository, IProductRepository productRepository)
        {
            _campaignRepository = campaignRepository;
            _productRepository = productRepository;
        }

        public async Task<Result<CampaignDto>> Handle(GetCampaignByIdQuery request, CancellationToken cancellationToken)
        {
            var campaign = await _campaignRepository
                .FindAsQueryable(src => src.Id == request.CampaignId).Include(l => l.ProductCampaigns)
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == request.CampaignId, cancellationToken);

            if (campaign is null)
                return CampaignErrors.CampaignNotFound;

            var product = await _productRepository.FindAsQueryable(f => f.Id == campaign.ProductId).FirstOrDefaultAsync(cancellationToken);

            return Result.Success(new CampaignDto(
                campaign.Id,
                campaign.Name,
                campaign.IsActive,
                new ProductVm(
                    campaign.ProductId,
                    product?.Name ?? string.Empty)
            ));
        }
    }
}
