namespace LandingPages.Contracts.Leads
{
    public sealed record AssignUserToLeadRequest(Guid LeadId, Guid UserId);
}
