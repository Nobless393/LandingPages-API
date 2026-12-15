namespace LandingPages.Contracts.Campaigns
{
    public sealed record CampaignNoProdDto(
        int? Id,
        string Name,
        bool isActive);
}
