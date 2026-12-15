namespace LandingPages.Contracts.Campaigns
{
    public sealed record class CampaignVm(
        int Id,
        string Name,
        int productId,
        bool IsActive);
}
