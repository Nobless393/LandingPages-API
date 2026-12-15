using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class LeadStatusHistory : BaseAuditableEntity<int>
    {
        public Guid LeadId { get; set; }
        public int ManagementLeadId { get; set; }
        public string? Description { get; set; }

        public virtual Lead Lead { get; set; }
        public virtual ManagementLead ManagementLead { get; set; }
    }
}
