namespace LandingPages.Contracts.Campaigns
{
    public sealed record class CampaignLeadsDto(
        int Id,
        string Name,
        bool IsActive
        );
}
