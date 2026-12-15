using LandingPages.Contracts.Product;

namespace LandingPages.Contracts.Campaigns
{
    public sealed record class CampaignDto(
        int? Id,
        string Name,
        bool IsActive,
        ProductVm? Product);
}
