using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Contracts.Product.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    public class GetLandingByProductNameQueryHandler : IQueryHandler<GetLandingByProductNameQuery, LandingProd>
    {
        private readonly IProductRepository _productRepository;
        private readonly ILandingRepository _landingRepository;
        private readonly IProductCampaignRepository _productCampaignRepository;

        public GetLandingByProductNameQueryHandler(
            IProductRepository productRepository,
            ILandingRepository landingRepository,
            IProductCampaignRepository productCampaignRepository)
        {
            _productRepository = productRepository;
            _landingRepository = landingRepository;
            _productCampaignRepository = productCampaignRepository;
        }

        public async Task<Result<LandingProd>> Handle(
            GetLandingByProductNameQuery request,
            CancellationToken cancellationToken)
        {
            var product = await _productRepository
                .FindAsQueryable(p => p.Name.ToLower() == request.Name.ToLower())
                .FirstOrDefaultAsync(cancellationToken);

            if (product == null)
                return ProductErrors.ProductNotFound;

            var productCampaign = await _productCampaignRepository
                .FindAsQueryable(pl => pl.ProductId == product.Id)
                .Include(pl => pl.Campaign)
                .FirstOrDefaultAsync(cancellationToken);

            if (productCampaign == null)
                return LandingErrors.LandingNotFound;

            var landing = await _landingRepository
                .FindAsQueryable(l => l.CampaignId == productCampaign.CampaignId && l.IsVisible && l.State && l.Campaign.IsActive)
                .Include(l => l.Campaign)
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (landing == null)
                return LandingErrors.LandingNotFound;

            var landingVm = new LandingProd(
                landing.Id,
                landing.TemplateName,
                landing.Title,
                landing.Description,
                landing.Image,
                landing.State,
                landing.IsVisible,
                landing.FormDefinitionJson,
                new CampaignNoProdDto(
                    landing.CampaignId,
                    landing.Campaign.Name,
                    landing.Campaign.IsActive)
            );

            return Result.Success(landingVm);
        }
    }
}
