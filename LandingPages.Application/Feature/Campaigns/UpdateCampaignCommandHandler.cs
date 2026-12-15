using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Product.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Campaigns
{
    public class UpdateCampaignCommandHandler(
        ICampaignRepository campaignRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<UpdateCampaignCommand, CampaignResponse>
    {
        public async Task<Result<CampaignResponse>> Handle(UpdateCampaignCommand request, CancellationToken cancellationToken)
        {
            var data = request.CampaignRequest;

            var campaign = await campaignRepository
                .FindAsQueryable(x => x.Id == request.CampaignId)
                .Include(c => c.ProductCampaigns)
                .FirstOrDefaultAsync(cancellationToken);

            if (campaign is null)
                return CampaignErrors.CampaignNotFound;

            var nameTaken = await campaignRepository
                .FindAsQueryable(x => x.Id != campaign.Id && x.Name.ToLower() == data.Name.ToLower())
                .AnyAsync(cancellationToken);
            if (nameTaken)
                return CampaignErrors.CampaignAlreadyExist;

            var productExists = await productRepository
                .FindAsQueryable(p => p.Id == data.ProductId)
                .AnyAsync(cancellationToken);
            if (!productExists)
                return ProductErrors.ProductNotFound;

            campaign.Name = data.Name;
            campaign.ProductId = data.ProductId;
            campaign.IsActive = data.IsActive;
            campaign.LastModifiedBy = currentUser.Id;
            campaign.LastModified = DateTimeOffset.UtcNow;

            // Una campaña tiene un único producto: se reemplaza la relación si cambió.
            if (campaign.ProductCampaigns.All(pc => pc.ProductId != data.ProductId) || campaign.ProductCampaigns.Count != 1)
            {
                campaign.ProductCampaigns.Clear();
                campaign.ProductCampaigns.Add(new ProductCampaigns { ProductId = data.ProductId, CampaignId = campaign.Id });
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new CampaignResponse(campaign.Id, campaign.Name, data.ProductId, campaign.IsActive);
        }
    }
}
