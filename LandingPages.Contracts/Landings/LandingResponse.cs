namespace LandingPages.Contracts.Landings
{
    public sealed record LandingResponse(
        Guid LandingId,
        string TemplateName,
        string Title,
        string Description,
        string? Image,
        string FormDefinitionJson,
        bool State,
        bool IsVisbile,
        int CampaignId);
}
