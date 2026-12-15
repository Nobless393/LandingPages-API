namespace LandingPages.Contracts.LeadStatusHistories
{
    public sealed class LeadStatusHistoryVm
    {
        public int Id { get; set; }
        public Guid LeadId { get; set; }
        public int ManagementLeadId { get; set; }
        public string Description { get; set; }
        public DateTimeOffset? LastModified { get; set; }
    }
}
