using LandingPages.Contracts.Campaigns;

namespace LandingPages.Contracts.Landings
{
    public sealed record class LandingProd(
        Guid Id,
        string TemplateName,
        string Title,
        string Description,
        string Image,
        bool State,
        bool IsVisible,
        string FormDefinitionJson,
        CampaignNoProdDto Campaign);
}
