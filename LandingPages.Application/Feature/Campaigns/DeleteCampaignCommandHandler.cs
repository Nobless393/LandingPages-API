using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Campaigns
{
    public class DeleteCampaignCommandHandler(
        ICampaignRepository campaignRepository,
        IUnitOfWork unitOfWork) : ICommandHandler<DeleteCampaignCommand>
    {
        public async Task<Result> Handle(DeleteCampaignCommand request, CancellationToken cancellationToken)
        {
            var campaign = await campaignRepository
                .FindAsQueryable(x => x.Id == request.CampaignId)
                .Include(c => c.ProductCampaigns)
                .Include(c => c.UserCampaigns)
                .FirstOrDefaultAsync(cancellationToken);

            if (campaign is null)
                return CampaignErrors.CampaignNotFound;

            var inUse = await campaignRepository
                .FindAsQueryable(c => c.Id == campaign.Id && (c.Landings.Any() || c.Leads.Any()))
                .AnyAsync(cancellationToken);
            if (inUse)
                return CampaignErrors.CampaignInUse;

            // Las relaciones con productos y usuarios se borran junto con la campaña.
            campaignRepository.Delete(campaign);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
