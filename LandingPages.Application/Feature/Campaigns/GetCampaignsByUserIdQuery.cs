using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;

namespace LandingPages.Application.Feature.Campaigns
{
    public sealed record GetCampaignsByUserIdQuery(Guid UserId) : IQuery<List<CampaignDto>>;
}
