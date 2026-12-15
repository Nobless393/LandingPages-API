namespace LandingPages.Contracts.Campaigns
{
    public sealed record CampaignResponse(
        int CampaignId,
        string Name,
        int productId,
        bool IsActive);
}
