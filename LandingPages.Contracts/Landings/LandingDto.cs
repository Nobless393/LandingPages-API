namespace LandingPages.Contracts.Landings
{
    public sealed record class LandingDto(
        Guid? Id,
        string TemplateName,
        string Title,
        string Description,
        bool State
        );
}
