namespace LandingPages.Contracts.Landings
{
    public sealed record class LandingVm(
        Guid Id,
        string TemplateName,
        string Title,
        string Description,
        string Image,
        bool State,
        string FormDefinitionJson,
        int CampaignId,
        bool isActive);
}
