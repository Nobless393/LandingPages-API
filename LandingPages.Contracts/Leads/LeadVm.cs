namespace LandingPages.Contracts.Leads
{
    public sealed record class LeadVm(
        Guid LeadId,
        Guid? LandingId,
        int? CampaignId,
        Guid? AssignedTo,
        int MangementLeadId,
        string ResponseDataJson,
        int? productId);
}
