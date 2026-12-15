using LandingPages.Domain.Common.Primitives;
using LandingPages.Domain.Identities;

namespace LandingPages.Domain.Entities
{
    public class Campaign : BaseAuditableEntity<int>
    {
        public string Name { get; set; }
        public bool IsActive { get; set; }
        public int ProductId { get; set; }

        public virtual ICollection<Landing> Landings { get; set; }
        public virtual ICollection<Lead> Leads { get; set; }
        public virtual ICollection<UserCampaign> UserCampaigns { get; set; }
        public virtual ICollection<ProductCampaigns> ProductCampaigns { get; set; }
    }
}
