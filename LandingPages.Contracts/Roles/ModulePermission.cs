namespace LandingPages.Contracts.Roles
{
    public sealed record ModulePermission(
        string ModuleName,
        List<string> Actions
        );
}
