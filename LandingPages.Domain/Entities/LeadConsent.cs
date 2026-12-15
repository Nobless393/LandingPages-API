using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class LeadConsent : BaseAuditableEntity<Guid>
    {
        public Guid LeadId { get; set; }
        public string IpAddress { get; set; }
        public bool AcceptedTerms { get; set; }
        public DateTimeOffset ConsentDate { get; set; }

        public virtual Lead Lead { get; set; }
    }
}
