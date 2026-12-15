namespace LandingPages.Contracts.LeadStatusHistories
{
    public class LeadStatusHistoryRequest
    {
        public Guid LeadId { get; set; }
        public int ManagementLeadId { get; set; }
        public string Description { get; set; }
    }
}
