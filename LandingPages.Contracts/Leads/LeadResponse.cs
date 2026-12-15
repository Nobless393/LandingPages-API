namespace LandingPages.Contracts.Leads
{
    public sealed record LeadResponse(
        Guid LeadId,
        Guid? LandingId,
        int? CampaignId,
        Guid? AssignedTo,
        int MangementLeadId,
        string ResponseDataJson,
        int? ProductId
    );
}
