using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class ManagementLead : BaseAuditableEntity<int>
    {
        public string StateManagement { get; set; }

        public List<Lead> Leads { get; set; }
        public List<LeadStatusHistory> LeadStatusHistories { get; set; }
    }
}
