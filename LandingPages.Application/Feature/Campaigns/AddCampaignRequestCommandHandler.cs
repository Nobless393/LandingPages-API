using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Product.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Campaigns
{
    public class AddCampaignRequestCommandHandler(
        ICampaignRepository campaignRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<AddCampaignRequestCommand, int>
    {
        public async Task<Result<int>> Handle(
            AddCampaignRequestCommand request,
            CancellationToken cancellationToken)
        {
            var data = request.CampaignRequest;

            var nameTaken = await campaignRepository
                .FindAsQueryable(c => c.Name.ToLower() == data.Name.ToLower())
                .AnyAsync(cancellationToken);
            if (nameTaken)
                return CampaignErrors.CampaignAlreadyExist;

            var productExists = await productRepository
                .FindAsQueryable(p => p.Id == data.ProductId)
                .AnyAsync(cancellationToken);
            if (!productExists)
                return ProductErrors.ProductNotFound;

            var campaign = new Campaign
            {
                Name = data.Name,
                IsActive = data.IsActive,
                ProductId = data.ProductId,
                Created = DateTimeOffset.UtcNow,
                CreatedBy = currentUser.Id,
                ProductCampaigns = [new ProductCampaigns { ProductId = data.ProductId }]
            };

            // Campaña y relación con el producto se guardan en una sola operación.
            campaignRepository.AddEntity(campaign);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(campaign.Id);
        }
    }
}
