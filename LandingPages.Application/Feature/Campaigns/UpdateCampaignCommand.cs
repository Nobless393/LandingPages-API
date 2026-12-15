using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;

namespace LandingPages.Application.Feature.Campaigns
{
    public sealed record UpdateCampaignCommand(int CampaignId, CampaignRequest CampaignRequest) : ICommand<CampaignResponse>;
}
