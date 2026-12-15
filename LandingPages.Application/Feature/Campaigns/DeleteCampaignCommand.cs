using LandingPages.Application.Abstractions.Messaging;

namespace LandingPages.Application.Feature.Campaigns
{
    public sealed record DeleteCampaignCommand(int CampaignId) : ICommand;
}
