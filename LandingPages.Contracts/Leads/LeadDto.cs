using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;

namespace LandingPages.Contracts.Leads
{
    public class LeadDto
    {
        public Guid LeadId { get; set; }
        public LandingDto Landing { get; set; }
        public CampaignLeadsDto Campaign { get; set; }
        public Guid? AssignedTo { get; set; }
        public int MangementLeadId { get; set; }
        public string ManagementName { get; set; }
        public string ResponseDataJson { get; set; }
    }
}
