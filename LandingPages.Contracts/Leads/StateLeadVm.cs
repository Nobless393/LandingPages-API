namespace LandingPages.Contracts.Leads
{
    public sealed record class StateLeadVm(
        int Id,
        string StateManagement,
        DateTimeOffset Created
    );
}
