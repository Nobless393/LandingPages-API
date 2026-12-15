using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;

namespace LandingPages.Application.Feature.Campaigns
{
    public sealed record GetCampaignsQuery : IQuery<List<CampaignDto>>;
}
