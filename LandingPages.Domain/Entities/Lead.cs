using LandingPages.Domain.Common.Primitives;
using LandingPages.Domain.Identities;

namespace LandingPages.Domain.Entities
{
    public class Lead : BaseAuditableEntity<Guid>
    {
        public Guid? LandingId { get; set; }
        public int? CampaignId { get; set; }
        public Guid? AssignedTo { get; set; }
        public int ManagementLeadId { get; set; }
        public string ResponseDataJson { get; set; }
        public int? ProductId { get; set; }

        public virtual Landing? Landing { get; set; }
        public virtual Campaign? Campaign { get; set; }
        public virtual User? AssignedUser { get; set; }
        public virtual ManagementLead ManagementLead { get; set; }
        public List<LeadStatusHistory> LeadStatusHistories { get; set; }
        public virtual LeadConsent? LeadConsent { get; set; }
    }
}
