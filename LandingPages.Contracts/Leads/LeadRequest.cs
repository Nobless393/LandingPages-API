namespace LandingPages.Contracts.Leads
{
    public class LeadRequest
    {
        public Guid? LandingId { get; set; }
        public int? CampaignId { get; set; }
        public Guid? AssignedTo { get; set; }
        public int ManagementLeadId { get; set; }
        public string ResponseDataJson { get; set; }
        public int? ProductId { get; set; }
        public bool HasAcceptedTerms { get; set; }

        public LeadRequest(
            Guid? landingId,
            int? campaignId,
            Guid? assignedTo,
            int managementLeadId,
            string responseDataJson,
            int? productId,
            bool hasAcceptedTerms)
        {
            LandingId = landingId;
            CampaignId = campaignId;
            AssignedTo = assignedTo;
            ManagementLeadId = managementLeadId;
            ResponseDataJson = responseDataJson;
            ProductId = productId;
            HasAcceptedTerms = hasAcceptedTerms;
        }
    }
}
